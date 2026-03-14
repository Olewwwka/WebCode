using RunnerService.Core.Enums;

namespace RunnerService.Core.Abstractions;

public interface ISandboxService
{
    Task<string> CreateSandboxAsync(Guid jobId, CancellationToken cancellationToken = default);

    Task LoadProjectFilesAsync(
        string sandboxPath,
        Guid projectId,
        Func<ProjectFile, Task<string>> getFileContentAsync,
        IEnumerable<ProjectFile> projectFiles,
        CancellationToken cancellationToken = default);
    Task CreateRunnerMetaAsync(
        string sandboxPath,
        ExecutionLanguage language,
        string? entryPoint,
        string? command,
        int timeoutSeconds,
        CancellationToken cancellationToken = default);
    Task CopyRunScriptAsync(string sandboxPath, CancellationToken cancellationToken = default);
    Task SyncSandboxToMinikubeAsync(string sandboxPath, CancellationToken cancellationToken = default);
    Task CleanupSandboxAsync(string sandboxPath, CancellationToken cancellationToken = default);
    string GetSandboxPath(Guid jobId);
    string GetKubernetesSandboxPath(Guid jobId);
}

