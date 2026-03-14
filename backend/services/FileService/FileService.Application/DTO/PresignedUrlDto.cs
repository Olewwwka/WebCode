namespace FileService.Application.DTO;

public class PresignedUrlDto
{
    public string UploadUrl { get; set; } = string.Empty;
    public Guid FileId { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class DownloadUrlDto
{
    public string DownloadUrl { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}


