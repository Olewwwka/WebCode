namespace IdentityService.Core.Abstractions.Services
{
    public interface IFileService
    {
        Task<string> SaveAvatarAsync(Stream fileStream, string fileName, Guid userId, CancellationToken cancellationToken);
        Task DeleteFileAsync(string filePath, CancellationToken cancellationToken);
        string GetUploadsPath();
    }
}
