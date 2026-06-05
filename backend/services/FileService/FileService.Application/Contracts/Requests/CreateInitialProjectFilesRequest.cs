namespace FileService.Application.Contracts.Requests;

public class CreateInitialProjectFilesRequest
{
    public Guid OwnerId { get; set; }
    public string Language { get; set; } = string.Empty;
}
