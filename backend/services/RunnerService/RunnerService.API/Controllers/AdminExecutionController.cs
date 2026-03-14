using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RunnerService.Core.Abstractions;

namespace RunnerService.API.Controllers;

[ApiController]
[Route("api/v1/admin/executions")]
[Authorize(Policy = "AdminPolicy")]
public class AdminExecutionController : ControllerBase
{
    private readonly IExecutionJobRepository _jobRepository;
    private readonly IKubernetesService _kubernetesService;
    private readonly ILogger<AdminExecutionController> _logger;

    public AdminExecutionController(
        IExecutionJobRepository jobRepository,
        IKubernetesService kubernetesService,
        ILogger<AdminExecutionController> logger)
    {
        _jobRepository = jobRepository;
        _kubernetesService = kubernetesService;
        _logger = logger;
    }

    [HttpGet("jobs")]
    public async Task<IActionResult> GetAllJobs(
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken cancellationToken = default)
    {
        var jobs = await _jobRepository.GetAllAsync(page, size, cancellationToken);
        var total = await _jobRepository.GetTotalCountAsync(cancellationToken);

        return Ok(new
        {
            Items = jobs,
            Page = page,
            PageSize = size,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)size)
        });
    }

    [HttpGet("jobs/{jobId}/logs")]
    public async Task<IActionResult> GetJobLogs(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetByIdAsync(jobId, cancellationToken);
        if (job == null)
        {
            return NotFound(new { Message = $"Job {jobId} not found" });
        }

        if (string.IsNullOrEmpty(job.PodName))
        {
            return Ok(new
            {
                JobId = jobId,
                Status = job.Status.ToString(),
                Output = job.Output,
                ErrorOutput = job.Error,
                Message = "Kubernetes job name not available"
            });
        }

        var logs = new List<string>();
        try
        {
            await foreach (var line in _kubernetesService.StreamJobLogsAsync(job.PodName, cancellationToken))
            {
                logs.Add(line);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to stream logs for job {JobId}", jobId);
        }

        return Ok(new
        {
            JobId = jobId,
            KubernetesJobName = job.PodName,
            Status = job.Status.ToString(),
            Output = job.Output,
            ErrorOutput = job.Error,
            ContainerLogs = logs
        });
    }

    [HttpGet("jobs/{jobId}/status")]
    public async Task<IActionResult> GetJobStatus(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetByIdAsync(jobId, cancellationToken);
        if (job == null)
        {
            return NotFound(new { Message = $"Job {jobId} not found" });
        }

        if (string.IsNullOrEmpty(job.PodName))
        {
            return Ok(new
            {
                JobId = jobId,
                Status = job.Status.ToString(),
                ExitCode = job.ExitCode
            });
        }

        var k8sStatus = await _kubernetesService.GetJobStatusAsync(job.PodName, cancellationToken);
        var exitCode = await _kubernetesService.GetJobExitCodeAsync(job.PodName, cancellationToken);
        var podName = await _kubernetesService.GetJobPodNameAsync(job.PodName, cancellationToken);

        return Ok(new
        {
            JobId = jobId,
            KubernetesJobName = job.PodName,
            PodName = podName,
            DbStatus = job.Status.ToString(),
            K8sStatus = k8sStatus.ToString(),
            ExitCode = exitCode ?? job.ExitCode
        });
    }

    [HttpDelete("jobs/{jobId}/k8s")]
    public async Task<IActionResult> DeleteK8sJob(Guid jobId, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetByIdAsync(jobId, cancellationToken);
        if (job == null)
        {
            return NotFound(new { Message = $"Job {jobId} not found" });
        }

        if (string.IsNullOrEmpty(job.PodName))
        {
            return BadRequest(new { Message = "Kubernetes job name not available" });
        }

        await _kubernetesService.DeleteJobAsync(job.PodName, cancellationToken);
        _logger.LogWarning("Admin deleted Kubernetes job {K8sJobName} for job {JobId}", job.PodName, jobId);

        return NoContent();
    }
}
