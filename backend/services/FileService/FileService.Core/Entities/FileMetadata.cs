namespace FileService.Core.Entities;

public class FileMetadata
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string MinIOObjectName { get; set; } = string.Empty;
    
    public string? FileType { get; set; }
    public long FileSize { get; set; }
    
    public Guid UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }
    public DateTime LastModifiedAt { get; set; }
    
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    
    public Guid? ParentDirectoryId { get; set; }
    public FileMetadata? ParentDirectory { get; set; }
    public List<FileMetadata>? Children { get; set; }
    
    public FileMetadata()
    {
        Children = new List<FileMetadata>();
    }
}


