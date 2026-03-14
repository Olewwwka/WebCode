namespace FileService.Application.Contracts.Requests;

public class CompleteFileUploadRequest
{
    public string MinIOObjectName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string? FileType { get; set; }
    public bool Overwrite { get; set; } = false;
}


