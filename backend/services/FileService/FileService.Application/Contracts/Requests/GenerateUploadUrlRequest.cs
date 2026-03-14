namespace FileService.Application.Contracts.Requests;

public class GenerateUploadUrlRequest
{
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string? FileType { get; set; }
    public string ContentType { get; set; } = "application/octet-stream";
    public bool Overwrite { get; set; } = false;
}


