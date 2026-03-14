using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RunnerService.Application.DTO;
using RunnerService.Application.UseCases.Commands;
using RunnerService.Core.Abstractions;
using RunnerService.Core.Entities;
using RunnerService.Core.Enums;
using RunnerService.Core.Exceptions;
using System.IO;
using ResourceLimits = RunnerService.Core.Abstractions.ResourceLimits;

namespace RunnerService.Application.UseCases.CommandHandlers;

public class CreateExecutionJobCommandHandler : IRequestHandler<CreateExecutionJobCommand, ExecutionJobDto>
{
    private readonly IExecutionJobRepository _jobRepository;
    private readonly IKubernetesService _kubernetesService;
    private readonly ISandboxService _sandboxService;
    private readonly IFileServiceClient _fileServiceClient;
    private readonly IPackageManagerDetector _packageManagerDetector;
    private readonly IHubContext<Hub> _hubContext;
    private readonly IMapper _mapper;
    private readonly ILogger<CreateExecutionJobCommandHandler> _logger;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public CreateExecutionJobCommandHandler(
        IExecutionJobRepository jobRepository,
        IKubernetesService kubernetesService,
        ISandboxService sandboxService,
        IFileServiceClient fileServiceClient,
        IPackageManagerDetector packageManagerDetector,
        IHubContext<Hub> hubContext,
        IMapper mapper,
        ILogger<CreateExecutionJobCommandHandler> logger,
        IServiceScopeFactory serviceScopeFactory)
    {
        _jobRepository = jobRepository;
        _kubernetesService = kubernetesService;
        _sandboxService = sandboxService;
        _fileServiceClient = fileServiceClient;
        _packageManagerDetector = packageManagerDetector;
        _hubContext = hubContext;
        _mapper = mapper;
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
    }

    public async Task<ExecutionJobDto> Handle(CreateExecutionJobCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating execution job for project {ProjectId}, language {Language}",
            request.ProjectId, request.Language);

        var job = new ExecutionJob
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            UserId = request.UserId,
            Language = request.Language,
            Code = request.Code,
            Input = request.Input,
            FilePath = request.EntryPoint,
            Status = JobStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            TimeoutSeconds = request.TimeoutSeconds ?? 30
        };

        await _jobRepository.CreateAsync(job, cancellationToken);

        ResourceLimits? resourceLimits = null;
        if (request.ResourceLimits != null)
        {
            resourceLimits = new ResourceLimits
            {
                Cpu = request.ResourceLimits.Cpu,
                Memory = request.ResourceLimits.Memory,
                TimeoutSeconds = request.ResourceLimits.TimeoutSeconds ?? request.TimeoutSeconds ?? 30,
                Namespace = "default"
            };
        }

        string? k8sJobName = null;
        string? sandboxPath = null;

        try
        {
            if (request.UseProjectFiles)
            {

                var projectFiles = (await _fileServiceClient.GetProjectFilesAsync(request.ProjectId, cancellationToken))
                    .Where(f => f.FileType != "directory")
                    .ToList();

                if (!projectFiles.Any())
                {
                    throw new ExecutionException("No files found in project");
                }


                var packageManager = _packageManagerDetector.DetectPackageManager(request.Language, projectFiles);


                sandboxPath = await _sandboxService.CreateSandboxAsync(job.Id, cancellationToken);


                await _sandboxService.LoadProjectFilesAsync(
                    sandboxPath,
                    request.ProjectId,
                    async (file) => await _fileServiceClient.GetFileContentAsync(request.ProjectId, file.FilePath, cancellationToken),
                    projectFiles,
                    cancellationToken);


                await _sandboxService.CreateRunnerMetaAsync(
                    sandboxPath,
                    request.Language,
                    request.EntryPoint,
                    null, 
                    job.TimeoutSeconds ?? 30,
                    cancellationToken);


                await _sandboxService.CopyRunScriptAsync(sandboxPath, cancellationToken);


                await _sandboxService.SyncSandboxToMinikubeAsync(sandboxPath, cancellationToken);


                var k8sSandboxPath = _sandboxService.GetKubernetesSandboxPath(job.Id);


                k8sJobName = await _kubernetesService.CreateJobAsync(
                    job,
                    k8sSandboxPath,
                    resourceLimits,
                    cancellationToken);
            }
            else
            {

                sandboxPath = await _sandboxService.CreateSandboxAsync(job.Id, cancellationToken);


                if (!string.IsNullOrEmpty(request.Code))
                {
                    var codeFilePath = request.Language switch
                    {
                        ExecutionLanguage.NodeJs => "index.js",
                        ExecutionLanguage.Python => "main.py",
                        ExecutionLanguage.CSharp => "Program.cs",
                        ExecutionLanguage.Java => "Main.java",
                        ExecutionLanguage.CPlusPlus => "main.cpp",
                        ExecutionLanguage.Go => "main.go",
                        ExecutionLanguage.Rust => "main.rs",
                        _ => "code.txt"
                    };

                    await File.WriteAllTextAsync(
                        Path.Combine(sandboxPath, codeFilePath),
                        request.Code,
                        cancellationToken);
                }


                await _sandboxService.CreateRunnerMetaAsync(
                    sandboxPath,
                    request.Language,
                    null,
                    null,
                    job.TimeoutSeconds ?? 30,
                    cancellationToken);


                await _sandboxService.CopyRunScriptAsync(sandboxPath, cancellationToken);


                k8sJobName = await _kubernetesService.CreateJobAsync(
                    job,
                    sandboxPath,
                    resourceLimits,
                    cancellationToken);
            }

            job.PodName = k8sJobName; 
            job.Status = JobStatus.Running;
            job.StartedAt = DateTime.UtcNow;
            await _jobRepository.UpdateAsync(job, cancellationToken);

            _logger.LogInformation("Execution job {JobId} created with Kubernetes Job {K8sJobName}", job.Id, k8sJobName);


            _ = Task.Run(async () => 
            {
                using var scope = _serviceScopeFactory.CreateScope();
                try
                {
                    await MonitorJobExecutionWithScope(job.Id, k8sJobName, sandboxPath, scope, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fatal error in background monitoring task for job {JobId}", job.Id);
                }
            });

            return _mapper.Map<ExecutionJobDto>(job);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create execution job {JobId}", job.Id);


            if (!string.IsNullOrEmpty(k8sJobName))
            {
                try
                {
                    await _kubernetesService.DeleteJobAsync(k8sJobName, cancellationToken);
                }
                catch (Exception cleanupEx)
                {
                    _logger.LogWarning(cleanupEx, "Failed to cleanup Kubernetes Job {JobName}", k8sJobName);
                }
            }

            if (!string.IsNullOrEmpty(sandboxPath))
            {
                try
                {
                    await _sandboxService.CleanupSandboxAsync(sandboxPath, cancellationToken);
                }
                catch (Exception cleanupEx)
                {
                    _logger.LogWarning(cleanupEx, "Failed to cleanup sandbox {SandboxPath}", sandboxPath);
                }
            }

            job.Status = JobStatus.Failed;
            job.Error = ex.Message;
            await _jobRepository.UpdateAsync(job, cancellationToken);
            throw;
        }
    }

    private async Task MonitorJobExecutionWithScope(
        Guid jobId, 
        string k8sJobName,
        string sandboxPath,
        IServiceScope scope, 
        CancellationToken cancellationToken)
    {
        var jobRepository = scope.ServiceProvider.GetRequiredService<IExecutionJobRepository>();
        var kubernetesService = scope.ServiceProvider.GetRequiredService<IKubernetesService>();
        var sandboxService = scope.ServiceProvider.GetRequiredService<ISandboxService>();
        var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<Hub>>();

        await MonitorJobExecution(jobId, k8sJobName, sandboxPath, jobRepository, kubernetesService, sandboxService, hubContext, cancellationToken);
    }

    private async Task MonitorJobExecution(
        Guid jobId,
        string k8sJobName,
        string sandboxPath,
        IExecutionJobRepository jobRepository,
        IKubernetesService kubernetesService,
        ISandboxService sandboxService,
        IHubContext<Hub> hubContext,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting monitoring for job {JobId}", jobId);

        var groupName = $"execution:{jobId}";

        ExecutionJob? job = null;
        try
        {
            job = await jobRepository.GetByIdAsync(jobId, cancellationToken);

            if (job == null || string.IsNullOrEmpty(k8sJobName))
            {
                _logger.LogWarning("Job {JobId} not found or Kubernetes Job name is empty", jobId);
                return;
            }

            var startTime = DateTime.UtcNow;
            var timeout = TimeSpan.FromSeconds(job.TimeoutSeconds ?? 30);

            _logger.LogInformation("Initialized monitoring variables for job {JobId}, timeout: {Timeout}s", jobId, timeout.TotalSeconds);


            var logBuffer = new List<string>();
            _logger.LogInformation("Starting log streaming for job {JobId}", jobId);

            _ = Task.Run(async () =>
            {
                try
                {
                    _logger.LogInformation("Log streaming task started for job {JobId}", jobId);
                    await foreach (var logLine in kubernetesService.StreamJobLogsAsync(k8sJobName, cancellationToken))
                    {
                        logBuffer.Add(logLine);
                        _logger.LogDebug("Sending log line to SignalR for job {JobId}: {Line}", jobId, logLine);
                        await hubContext.Clients.Group(groupName).SendAsync("LogOutput", new
                        {
                            JobId = jobId,
                            Line = logLine,
                            Timestamp = DateTime.UtcNow
                        }, cancellationToken);
                    }
                    _logger.LogInformation("Log streaming completed for job {JobId}", jobId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during log streaming for job {JobId}", jobId);
                }
            }, cancellationToken);


            var checkCount = 0;
            while (!cancellationToken.IsCancellationRequested)
            {
                checkCount++;
                _logger.LogInformation("Checking job {JobId} status (check #{CheckCount})", jobId, checkCount);

                var status = await kubernetesService.GetJobStatusAsync(k8sJobName, cancellationToken);

                _logger.LogInformation("Job {JobId} status: {Status}, elapsed: {Elapsed}s", 
                    jobId, status, (DateTime.UtcNow - startTime).TotalSeconds);

                if (status == JobStatus.Completed || status == JobStatus.Failed)
                {

                    var exitCode = await kubernetesService.GetJobExitCodeAsync(k8sJobName, cancellationToken);

                    string allLogs = logBuffer.Any() 
                        ? string.Join("\n", logBuffer)
                        : "No logs available";

                    if (status == JobStatus.Failed || (exitCode.HasValue && exitCode.Value != 0))
                    {
                        job.Status = JobStatus.Failed;
                        job.Error = allLogs;
                        job.Output = null;
                        job.ExitCode = exitCode ?? -1;
                        _logger.LogInformation("Job {JobId} failed with exit code {ExitCode}", jobId, exitCode);
                    }
                    else
                    {
                        job.Status = JobStatus.Completed;
                        job.Output = allLogs;
                        job.Error = null;
                        job.ExitCode = exitCode ?? 0;
                        _logger.LogInformation("Job {JobId} completed successfully with exit code {ExitCode}", jobId, exitCode);
                    }

                    job.CompletedAt = DateTime.UtcNow;
                    job.ExecutionTime = DateTime.UtcNow - startTime;


                    await hubContext.Clients.Group(groupName).SendAsync("ExecutionCompleted", new
                    {
                        JobId = jobId,
                        Status = job.Status.ToString(),
                        Output = job.Output,
                        Error = job.Error,
                        ExitCode = job.ExitCode,
                        ExecutionTime = job.ExecutionTime.TotalSeconds
                    }, cancellationToken);


                    await kubernetesService.DeleteJobAsync(k8sJobName, cancellationToken);
                    await sandboxService.CleanupSandboxAsync(sandboxPath, cancellationToken);

                    await jobRepository.UpdateAsync(job, cancellationToken);
                    break;
                }


                if (DateTime.UtcNow - startTime > timeout)
                {
                    job.Status = JobStatus.Timeout;
                    job.Error = $"Execution timeout after {timeout.TotalSeconds} seconds";
                    job.CompletedAt = DateTime.UtcNow;
                    job.ExecutionTime = timeout;

                    await hubContext.Clients.Group(groupName).SendAsync("ExecutionCompleted", new
                    {
                        JobId = jobId,
                        Status = "Timeout",
                        Error = job.Error,
                        ExecutionTime = timeout.TotalSeconds
                    }, cancellationToken);

                    await kubernetesService.DeleteJobAsync(k8sJobName, cancellationToken);
                    await sandboxService.CleanupSandboxAsync(sandboxPath, cancellationToken);
                    await jobRepository.UpdateAsync(job, cancellationToken);
                    break;
                }

                await Task.Delay(1000, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error monitoring job {JobId}", jobId);

            if (job != null)
            {
                job.Status = JobStatus.Failed;
                job.Error = ex.Message;
                job.CompletedAt = DateTime.UtcNow;
                await jobRepository.UpdateAsync(job, cancellationToken);

                await hubContext.Clients.Group(groupName).SendAsync("ExecutionCompleted", new
                {
                    JobId = jobId,
                    Status = "Failed",
                    Error = ex.Message
                }, cancellationToken);
            }


            try
            {
                await kubernetesService.DeleteJobAsync(k8sJobName, cancellationToken);
                await sandboxService.CleanupSandboxAsync(sandboxPath, cancellationToken);
            }
            catch (Exception cleanupEx)
            {
                _logger.LogWarning(cleanupEx, "Failed to cleanup resources for job {JobId}", jobId);
            }
        }
    }
}
