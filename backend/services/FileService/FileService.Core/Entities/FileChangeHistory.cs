namespace FileService.Core.Entities;

public class FileChangeHistory
{
    public Guid Id { get; set; }
    public Guid FileId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Patch { get; set; } = string.Empty;
    public string? PreviousContent { get; set; }
    public int StartLine { get; set; }
    public int EndLine { get; set; }
    public string ChangeType { get; set; } = "Modify";
    public DateTime Timestamp { get; set; }
    public FileMetadata? File { get; set; }
}
