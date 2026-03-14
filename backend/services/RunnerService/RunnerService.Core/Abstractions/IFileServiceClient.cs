namespace RunnerService.Core.Abstractions;

public interface IFileServiceClient
{
    Task<string> GetFileContentAsync(
        Guid projectId,
        string filePath,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ProjectFile>> GetProjectFilesAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<FileTree?> GetFileTreeAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}

public class ProjectFile
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public long FileSize { get; set; }
}

public class FileTree
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public List<FileTree>? Children { get; set; }
}

