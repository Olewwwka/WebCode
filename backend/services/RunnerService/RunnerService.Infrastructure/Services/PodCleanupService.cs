using k8s;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RunnerService.Core.Abstractions;
using RunnerService.Core.Enums;

namespace RunnerService.Infrastructure.Services;

public class PodCleanupServiceOptions
{
    public const string SectionName = "PodCleanup";
    public int CleanupIntervalMinutes { get; set; } = 30; 
    public int MaxPodAgeMinutes { get; set; } = 120; 
}

public class PodCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<PodCleanupService> _logger;
    private readonly PodCleanupServiceOptions _options;
    private readonly KubernetesServiceOptions _kubernetesOptions;

    public PodCleanupService(
        IServiceScopeFactory serviceScopeFactory,
        IOptions<PodCleanupServiceOptions> options,
        IOptions<KubernetesServiceOptions> kubernetesOptions,
        ILogger<PodCleanupService> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _options = options.Value;
        _kubernetesOptions = kubernetesOptions.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Pod cleanup service started. Cleanup interval: {Interval} minutes", 
            _options.CleanupIntervalMinutes);

        try
        {
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Pod cleanup service cancelled during startup delay");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupStalePodsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error during pod cleanup, will retry on next interval");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(_options.CleanupIntervalMinutes), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Pod cleanup service stopped");
    }

    private async Task CleanupStalePodsAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Starting pod cleanup");

        using var scope = _serviceScopeFactory.CreateScope();
        var kubernetesService = scope.ServiceProvider.GetRequiredService<IKubernetesService>();

        try
        {
            var namespaceName = _kubernetesOptions.DefaultNamespace;

            k8s.KubernetesClientConfiguration config;
            try
            {
                if (string.IsNullOrEmpty(_kubernetesOptions.ConfigPath))
                {
                    try
                    {
                        config = k8s.KubernetesClientConfiguration.InClusterConfig();
                    }
                    catch
                    {
                        config = k8s.KubernetesClientConfiguration.BuildConfigFromConfigFile();
                    }
                }
                else
                {
                    config = k8s.KubernetesClientConfiguration.BuildConfigFromConfigFile(_kubernetesOptions.ConfigPath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load Kubernetes configuration, skipping cleanup");
                return; 
            }

            k8s.Kubernetes? k8sClient = null;
            try
            {
                k8sClient = new k8s.Kubernetes(config);


                var jobs = await k8sClient.BatchV1.ListNamespacedJobAsync(
                    namespaceName,
                    labelSelector: "app=code-runner",
                    cancellationToken: cancellationToken);

                var now = DateTime.UtcNow;
                var maxAge = TimeSpan.FromMinutes(_options.MaxPodAgeMinutes);
                var cleanedCount = 0;

                foreach (var job in jobs.Items)
                {
                    try
                    {
                        var creationTimestamp = job.Metadata.CreationTimestamp;
                        var creationTime = creationTimestamp ?? now;
                        var jobAge = now - creationTime;

                        if (jobAge > maxAge)
                        {
                            var jobName = job.Metadata.Name;
                            _logger.LogInformation("Cleaning up stale job {JobName} (age: {Age} minutes)", 
                                jobName, jobAge.TotalMinutes);

                            var status = await kubernetesService.GetJobStatusAsync(jobName, cancellationToken);
                            if (status == JobStatus.Completed || status == JobStatus.Failed || status == JobStatus.Timeout)
                            {
                                await kubernetesService.DeleteJobAsync(jobName, cancellationToken);
                                cleanedCount++;
                                _logger.LogInformation("Deleted stale job {JobName}", jobName);
                            }
                            else if (status == JobStatus.Running)
                            {

                                var podName = await kubernetesService.GetJobPodNameAsync(jobName, cancellationToken);
                                if (!string.IsNullOrEmpty(podName))
                                {

                                    _logger.LogDebug("Job {JobName} is still running, skipping cleanup", jobName);
                                }
                                else
                                {

                                    _logger.LogWarning("Job {JobName} is running but pod not found, deleting", jobName);
                                    await kubernetesService.DeleteJobAsync(jobName, cancellationToken);
                                    cleanedCount++;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to cleanup job {JobName}", job.Metadata.Name);
                    }
                }


                var pods = await k8sClient.CoreV1.ListNamespacedPodAsync(
                    namespaceName,
                    labelSelector: "app=code-runner",
                    cancellationToken: cancellationToken);

                foreach (var pod in pods.Items)
                {
                    try
                    {
                        var creationTimestamp = pod.Metadata.CreationTimestamp;
                        var creationTime = creationTimestamp ?? now;
                        var podAge = now - creationTime;

                        if (podAge > maxAge)
                        {
                            var podName = pod.Metadata.Name;
                            var phase = pod.Status.Phase;
                            if (phase == "Succeeded" || phase == "Failed" || phase == "Unknown")
                            {
                                _logger.LogInformation("Cleaning up stale pod {PodName} (age: {Age} minutes)", 
                                    podName, podAge.TotalMinutes);
                                await k8sClient.CoreV1.DeleteNamespacedPodAsync(podName, namespaceName, cancellationToken: cancellationToken);
                                cleanedCount++;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to cleanup pod {PodName}", pod.Metadata.Name);
                    }
                }

                if (cleanedCount > 0)
                {
                    _logger.LogInformation("Pod cleanup completed. Cleaned {Count} stale pods", cleanedCount);
                }
                else
                {
                    _logger.LogDebug("Pod cleanup completed. No stale pods found");
                }
            }
            catch (TaskCanceledException)
            {
                _logger.LogDebug("Pod cleanup cancelled");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to list pods for cleanup: {Message}", ex.Message);
            }
            finally
            {
                k8sClient?.Dispose();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unexpected error in pod cleanup service: {Message}", ex.Message);
        }
    }
}

