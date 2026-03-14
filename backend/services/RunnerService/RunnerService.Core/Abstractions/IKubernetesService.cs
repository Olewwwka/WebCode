using RunnerService.Core.Entities;
using RunnerService.Core.Enums;

namespace RunnerService.Core.Abstractions;

public interface IKubernetesService
{
    Task<string> CreateJobAsync(
        ExecutionJob job,
        string sandboxPath,
        ResourceLimits? resourceLimits = null,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> StreamJobLogsAsync(
        string jobName,
        CancellationToken cancellationToken = default);

    Task<JobStatus> GetJobStatusAsync(
        string jobName,
        CancellationToken cancellationToken = default);

    Task<int?> GetJobExitCodeAsync(
        string jobName,
        CancellationToken cancellationToken = default);

    Task DeleteJobAsync(
        string jobName,
        CancellationToken cancellationToken = default);

    Task<bool> JobExistsAsync(
        string jobName,
        CancellationToken cancellationToken = default);

    Task<string?> GetJobPodNameAsync(
        string jobName,
        CancellationToken cancellationToken = default);
}

public class ResourceLimits
{
    public string? Cpu { get; set; } 
    public string? Memory { get; set; } 
    public int? TimeoutSeconds { get; set; } 
    public bool ReadOnlyRootFilesystem { get; set; } = true; 
    public bool RunAsNonRoot { get; set; } = true; 
    public string? Namespace { get; set; } = "default";
    public long? MaxProjectSizeBytes { get; set; } = 10485760; 
}

