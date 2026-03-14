using k8s;
using k8s.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RunnerService.Core.Abstractions;
using RunnerService.Core.Entities;
using RunnerService.Core.Enums;
using RunnerService.Core.Exceptions;
using ResourceLimits = RunnerService.Core.Abstractions.ResourceLimits;
using System.Text;

namespace RunnerService.Infrastructure.Services;

public class KubernetesServiceOptions
{
    public const string SectionName = "Kubernetes";
    public string ConfigPath { get; set; } = string.Empty; 
    public string DefaultNamespace { get; set; } = "default";
    public ResourceLimits DefaultResourceLimits { get; set; } = new();
    public Dictionary<string, string> ImageRegistry { get; set; } = new();
}

public class KubernetesService : IKubernetesService
{
    private readonly IKubernetes _k8s;
    private readonly ILogger<KubernetesService> _logger;
    private readonly KubernetesServiceOptions _options;

    public KubernetesService(
        IOptions<KubernetesServiceOptions> options,
        ILogger<KubernetesService> logger)
    {
        _options = options.Value;
        _logger = logger;

        KubernetesClientConfiguration config;

        try
        {
            if (string.IsNullOrEmpty(_options.ConfigPath))
            {
                try
                {
                    config = KubernetesClientConfiguration.InClusterConfig();
                    _logger.LogInformation("Using in-cluster Kubernetes configuration");
                }
                catch (k8s.Exceptions.KubeConfigException)
                {
                    _logger.LogWarning("In-cluster configuration not available, trying local kubeconfig");
                    config = KubernetesClientConfiguration.BuildConfigFromConfigFile();
                    _logger.LogInformation("Using local Kubernetes config from default location");
                }
            }
            else
            {
                config = KubernetesClientConfiguration.BuildConfigFromConfigFile(_options.ConfigPath);
                _logger.LogInformation("Using Kubernetes config from: {ConfigPath}", _options.ConfigPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load Kubernetes configuration. Make sure Kubernetes is running and kubeconfig is configured.");
            throw new ExecutionException("Kubernetes configuration error. Please ensure Kubernetes is running and kubeconfig is properly configured.", ex);
        }

        _k8s = new Kubernetes(config);
    }

    public async Task<string> CreateJobAsync(
        ExecutionJob job,
        string sandboxPath,
        ResourceLimits? resourceLimits = null,
        CancellationToken cancellationToken = default)
    {
        resourceLimits ??= _options.DefaultResourceLimits;
        var jobName = $"runner-{job.Language.ToString().ToLowerInvariant()}-{job.Id:N}";
        var namespaceName = resourceLimits.Namespace ?? _options.DefaultNamespace;

        _logger.LogInformation("Creating Job {JobName} in namespace {Namespace} for job {JobId}",
            jobName, namespaceName, job.Id);

        var image = GetContainerImage(job.Language);
        var requiresRoot = job.Language == ExecutionLanguage.CSharp || 
                          job.Language == ExecutionLanguage.Java || 
                          job.Language == ExecutionLanguage.CPlusPlus || 
                          job.Language == ExecutionLanguage.Rust;

        var runAsNonRoot = resourceLimits.RunAsNonRoot && !requiresRoot;

        if (requiresRoot && resourceLimits.RunAsNonRoot)
        {
            _logger.LogWarning("Image {Image} requires root access, but RunAsNonRoot is enabled. Disabling RunAsNonRoot for this job.", image);
        }

        var normalizedSandboxPath = sandboxPath.Replace('\\', '/');

        _logger.LogInformation("Using container image: {Image}, sandbox path: {SandboxPath} (normalized: {NormalizedPath})", 
            image, sandboxPath, normalizedSandboxPath);

        var k8sJob = new V1Job
        {
            Metadata = new V1ObjectMeta
            {
                Name = jobName,
                Labels = new Dictionary<string, string>
                {
                    { "app", "code-runner" },
                    { "job-id", job.Id.ToString() },
                    { "project-id", job.ProjectId.ToString() },
                    { "language", job.Language.ToString().ToLowerInvariant() }
                }
            },
            Spec = new V1JobSpec
            {
                BackoffLimit = 0,
                TtlSecondsAfterFinished = 300,
                Template = new V1PodTemplateSpec
                {
                    Spec = new V1PodSpec
                    {
                        RestartPolicy = "Never",
                        InitContainers = new List<V1Container>
                        {
                            new V1Container
                            {
                                Name = "file-copier",
                                Image = image,
                                ImagePullPolicy = "Never",
                                Command = new[] { "sh", "-c" },
                                Args = new[] { 
                                    "mkdir -p /tmp/workspace /tmp/workspace/obj /tmp/workspace/bin && " +
                                    "cp -r /workspace/. /tmp/workspace/ 2>/dev/null || cp -r /workspace/* /tmp/workspace/ 2>/dev/null || true && " +
                                    "dos2unix /tmp/workspace/run.sh 2>/dev/null || sed -i 's/\\r$//' /tmp/workspace/run.sh 2>/dev/null || true && " +
                                    "chmod -R +x /tmp/workspace/run.sh 2>/dev/null || true && " +
                                    "chmod -R 777 /tmp/workspace 2>/dev/null || true && " +
                                    "chown -R 1000:1000 /tmp/workspace 2>/dev/null || true && " +
                                    "ls -la /tmp/workspace/ || true"
                                },
                                VolumeMounts = new List<V1VolumeMount>
                                {
                                    new V1VolumeMount
                                    {
                                        Name = "workspace",
                                        MountPath = "/workspace"
                                    },
                                    new V1VolumeMount
                                    {
                                        Name = "workspace-copy",
                                        MountPath = "/tmp/workspace"
                                    }
                                },
                                SecurityContext = new V1SecurityContext
                                {
                                    RunAsUser = 0,
                                    RunAsGroup = 0,
                                    RunAsNonRoot = false
                                }
                            }
                        },
                        Containers = new List<V1Container>
                        {
                            new V1Container
                            {
                                Name = "executor",
                                Image = image,
                                ImagePullPolicy = "Never",
                                Command = new[] { "/bin/bash", "-c" },
                                Args = new[] { "/bin/bash /tmp/workspace/run.sh" },
                                WorkingDir = "/tmp/workspace",
                                VolumeMounts = new List<V1VolumeMount>
                                {
                                    new V1VolumeMount
                                    {
                                        Name = "workspace-copy",
                                        MountPath = "/tmp/workspace"
                                    }
                                },
                                Resources = new V1ResourceRequirements
                                {
                                    Requests = new Dictionary<string, ResourceQuantity>
                                    {
                                        { "cpu", new ResourceQuantity(resourceLimits.Cpu ?? "100m") },
                                        { "memory", new ResourceQuantity(resourceLimits.Memory ?? "128Mi") }
                                    },
                                    Limits = new Dictionary<string, ResourceQuantity>
                                    {
                                        { "cpu", new ResourceQuantity(resourceLimits.Cpu ?? "500m") },
                                        { "memory", new ResourceQuantity(resourceLimits.Memory ?? "512Mi") }
                                    }
                                },
                                SecurityContext = new V1SecurityContext
                                {
                                    RunAsNonRoot = runAsNonRoot,
                                    RunAsUser = runAsNonRoot ? 1000 : 0,
                                    RunAsGroup = runAsNonRoot ? 1000 : 0,
                                    ReadOnlyRootFilesystem = false,
                                    AllowPrivilegeEscalation = false,
                                    Capabilities = new V1Capabilities
                                    {
                                        Drop = new List<string> { "ALL" }
                                    }
                                }
                            }
                        },
                        Volumes = new List<V1Volume>
                        {
                            new V1Volume
                            {
                                Name = "workspace",
                                HostPath = new V1HostPathVolumeSource
                                {
                                    Path = normalizedSandboxPath,
                                    Type = "DirectoryOrCreate"
                                }
                            },
                            new V1Volume
                            {
                                Name = "workspace-copy",
                                EmptyDir = new V1EmptyDirVolumeSource()
                            }
                        }
                    }
                }
            }
        };

        try
        {
            await _k8s.BatchV1.CreateNamespacedJobAsync(k8sJob, namespaceName, cancellationToken: cancellationToken);
            _logger.LogInformation("Job {JobName} created successfully", jobName);
            return jobName;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create Job {JobName}", jobName);
            throw new ExecutionException($"Failed to create Job: {ex.Message}", ex);
        }
    }

    public async IAsyncEnumerable<string> StreamJobLogsAsync(
        string jobName,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var namespaceName = _options.DefaultNamespace;
        _logger.LogInformation("Starting log streaming from Job {JobName}", jobName);

        var podName = await GetJobPodNameAsync(jobName, cancellationToken);
        if (string.IsNullOrEmpty(podName))
        {
            _logger.LogWarning("No pod found for Job {JobName}, waiting...", jobName);

            for (int i = 0; i < 30; i++)
            {
                await Task.Delay(1000, cancellationToken);
                podName = await GetJobPodNameAsync(jobName, cancellationToken);
                if (!string.IsNullOrEmpty(podName))
                {
                    break;
                }
            }

            if (string.IsNullOrEmpty(podName))
            {
                _logger.LogError("Pod not found for Job {JobName} after waiting", jobName);
                yield break;
            }
        }

        _logger.LogInformation("Streaming logs from pod {PodName} for Job {JobName}", podName, jobName);

        await WaitForPodReadyAsync(podName, cancellationToken);

        Stream? logStream = null;
        try
        {
            logStream = await _k8s.CoreV1.ReadNamespacedPodLogAsync(
                podName,
                namespaceName,
                container: "executor",
                follow: true,
                timestamps: false,
                cancellationToken: cancellationToken);
        }
        catch (k8s.Autorest.HttpOperationException ex) when (ex.Response?.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            _logger.LogWarning("Cannot stream logs yet - container not started. Pod: {PodName}, Error: {Error}", 
                podName, ex.Message);
            yield break;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to stream logs from pod {PodName}", podName);
            yield break;
        }

        if (logStream == null)
        {
            yield break;
        }

        using (logStream)
        using (var reader = new StreamReader(logStream))
        {
            string? line;
            while ((line = await reader.ReadLineAsync()) != null && !cancellationToken.IsCancellationRequested)
            {
                yield return line;
            }
        }
    }

    public async Task<JobStatus> GetJobStatusAsync(
        string jobName,
        CancellationToken cancellationToken = default)
    {
        var namespaceName = _options.DefaultNamespace;
        _logger.LogDebug("Getting status of Job {JobName}", jobName);

        try
        {
            var job = await _k8s.BatchV1.ReadNamespacedJobAsync(
                jobName,
                namespaceName,
                cancellationToken: cancellationToken);

            if (job.Status.Succeeded.HasValue && job.Status.Succeeded > 0)
            {
                return JobStatus.Completed;
            }

            if (job.Status.Failed.HasValue && job.Status.Failed > 0)
            {
                return JobStatus.Failed;
            }

            var podName = await GetJobPodNameAsync(jobName, cancellationToken);
            if (!string.IsNullOrEmpty(podName))
            {
                try
                {
                    var pod = await _k8s.CoreV1.ReadNamespacedPodStatusAsync(
                        podName,
                        namespaceName,
                        cancellationToken: cancellationToken);

                    var phase = pod.Status.Phase;

                    if (phase == "Pending")
                    {
                        var podFull = await _k8s.CoreV1.ReadNamespacedPodAsync(podName, namespaceName, cancellationToken: cancellationToken);
                        if (podFull?.Status?.Conditions != null)
                        {
                            foreach (var condition in podFull.Status.Conditions)
                            {
                                if (condition.Status == "False" && !string.IsNullOrEmpty(condition.Reason))
                                {
                                    _logger.LogWarning("Pod {PodName} condition: {Type}={Status}, Reason: {Reason}, Message: {Message}",
                                        podName, condition.Type, condition.Status, condition.Reason, condition.Message);
                                }
                            }
                        }

                        if (pod.Status.ContainerStatuses != null)
                        {
                            foreach (var containerStatus in pod.Status.ContainerStatuses)
                            {
                                if (containerStatus.State?.Waiting != null)
                                {
                                    _logger.LogWarning("Container {ContainerName} waiting: Reason={Reason}, Message={Message}",
                                        containerStatus.Name, containerStatus.State.Waiting.Reason, containerStatus.State.Waiting.Message);
                                }
                            }
                        }
                    }

                    return phase switch
                    {
                        "Pending" => JobStatus.Pending,
                        "Running" => JobStatus.Running,
                        "Succeeded" => JobStatus.Completed,
                        "Failed" => JobStatus.Failed,
                        _ => JobStatus.Pending
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Error reading Pod status for {PodName}", podName);
                }
            }

            return JobStatus.Running;
        }
        catch (k8s.Exceptions.KubernetesClientException ex)
        {
            _logger.LogWarning("Job {JobName} not found", jobName);
            return JobStatus.Failed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get status of Job {JobName}", jobName);
            return JobStatus.Failed;
        }
    }

    public async Task<int?> GetJobExitCodeAsync(
        string jobName,
        CancellationToken cancellationToken = default)
    {
        var namespaceName = _options.DefaultNamespace;

        try
        {
            var podName = await GetJobPodNameAsync(jobName, cancellationToken);
            if (string.IsNullOrEmpty(podName))
            {
                return null;
            }

            var pod = await _k8s.CoreV1.ReadNamespacedPodAsync(podName, namespaceName, cancellationToken: cancellationToken);

            if (pod.Status?.ContainerStatuses != null && pod.Status.ContainerStatuses.Any())
            {
                var containerStatus = pod.Status.ContainerStatuses.FirstOrDefault();
                if (containerStatus?.State?.Terminated != null)
                {
                    return containerStatus.State.Terminated.ExitCode;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get exit code for Job {JobName}", jobName);
            return null;
        }
    }

    public async Task DeleteJobAsync(
        string jobName,
        CancellationToken cancellationToken = default)
    {
        var namespaceName = _options.DefaultNamespace;
        _logger.LogInformation("Deleting Job {JobName}", jobName);

        try
        {
            await _k8s.BatchV1.DeleteNamespacedJobAsync(
                jobName,
                namespaceName,
                cancellationToken: cancellationToken);

            _logger.LogInformation("Job {JobName} deleted successfully", jobName);
        }
        catch (k8s.Exceptions.KubernetesClientException ex)
        {
            _logger.LogDebug("Job {JobName} not found (may already be deleted)", jobName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete Job {JobName}", jobName);
        }
    }

    public async Task<bool> JobExistsAsync(
        string jobName,
        CancellationToken cancellationToken = default)
    {
        var namespaceName = _options.DefaultNamespace;
        try
        {
            await _k8s.BatchV1.ReadNamespacedJobAsync(jobName, namespaceName, cancellationToken: cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string?> GetJobPodNameAsync(
        string jobName,
        CancellationToken cancellationToken = default)
    {
        var namespaceName = _options.DefaultNamespace;

        try
        {
            var pods = await _k8s.CoreV1.ListNamespacedPodAsync(
                namespaceName,
                labelSelector: $"job-name={jobName}",
                cancellationToken: cancellationToken);

            return pods.Items.FirstOrDefault()?.Metadata?.Name;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get pod name for Job {JobName}", jobName);
            return null;
        }
    }

    private async Task WaitForPodReadyAsync(string podName, CancellationToken cancellationToken)
    {
        var namespaceName = _options.DefaultNamespace;
        var maxWaitTime = TimeSpan.FromMinutes(2);
        var startTime = DateTime.UtcNow;

        _logger.LogInformation("Waiting for pod {PodName} to become ready...", podName);

        while (DateTime.UtcNow - startTime < maxWaitTime)
        {
            try
            {
                var pod = await _k8s.CoreV1.ReadNamespacedPodAsync(podName, namespaceName, cancellationToken: cancellationToken);
                var phase = pod.Status.Phase;

                // Проверяем что основной контейнер executor запустился
                var executorStatus = pod.Status.ContainerStatuses?
                    .FirstOrDefault(c => c.Name == "executor");

                if (executorStatus != null)
                {
                    // Контейнер запущен или завершён - можно читать логи
                    if (executorStatus.State?.Running != null || 
                        executorStatus.State?.Terminated != null)
                    {
                        _logger.LogInformation("Container executor in pod {PodName} is ready (phase: {Phase})", podName, phase);
                        return;
                    }
                    
                    // Контейнер ждёт - логируем причину
                    if (executorStatus.State?.Waiting != null)
                    {
                        _logger.LogDebug("Container executor waiting: {Reason}", executorStatus.State.Waiting.Reason);
                    }
                }

                // Pod завершился (успех или ошибка)
                if (phase == "Succeeded" || phase == "Failed")
                {
                    _logger.LogInformation("Pod {PodName} completed with phase {Phase}", podName, phase);
                    return;
                }

                await Task.Delay(500, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Error checking pod {PodName} status", podName);
                await Task.Delay(1000, cancellationToken);
            }
        }

        _logger.LogWarning("Pod {PodName} did not become ready in time", podName);
    }

    private string GetContainerImage(ExecutionLanguage language)
    {
        var imageKey = language.ToString().ToLowerInvariant();
        if (_options.ImageRegistry.TryGetValue(imageKey, out var customImage))
        {
            return customImage;
        }

        return language switch
        {
            ExecutionLanguage.NodeJs => "devcloud-node:latest",
            ExecutionLanguage.Python => "devcloud-python:latest",
            ExecutionLanguage.CSharp => "devcloud-dotnet:latest",
            ExecutionLanguage.Java => "devcloud-java:latest",
            ExecutionLanguage.CPlusPlus => "devcloud-cpp:latest",
            ExecutionLanguage.Go => "devcloud-go:latest",
            ExecutionLanguage.Rust => "devcloud-rust:latest",
            _ => throw new UnsupportedLanguageException(language.ToString())
        };
    }
}
