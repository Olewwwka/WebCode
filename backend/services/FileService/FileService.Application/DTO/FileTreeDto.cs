namespace FileService.Application.DTO;

public class FileTreeDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public long FileSize { get; set; }
    public List<FileTreeDto>? Children { get; set; }
}


