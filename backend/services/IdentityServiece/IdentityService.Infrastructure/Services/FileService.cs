using IdentityService.Core.Abstractions.Services;
using Microsoft.AspNetCore.Hosting;

namespace IdentityService.Infrastructure.Services
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _environment;

        public FileService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public string GetUploadsPath()
        {
            return Path.Combine(_environment.ContentRootPath, "wwwroot", "uploads", "avatars");
        }

        public async Task<string> SaveAvatarAsync(Stream fileStream, string fileName, Guid userId, CancellationToken cancellationToken)
        {
            var uploadsPath = GetUploadsPath();

            if (!Directory.Exists(uploadsPath))
            {
                Directory.CreateDirectory(uploadsPath);
            }

            var fileExtension = Path.GetExtension(fileName).ToLowerInvariant();
            var uniqueFileName = $"{userId}_{DateTime.UtcNow:yyyyMMddHHmmss}{fileExtension}";
            var filePath = Path.Combine(uploadsPath, uniqueFileName);

            using (var outputStream = new FileStream(filePath, FileMode.Create))
            {
                await fileStream.CopyToAsync(outputStream, cancellationToken);
            }

            return $"/uploads/avatars/{uniqueFileName}";
        }

        public Task DeleteFileAsync(string filePath, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                return Task.CompletedTask;
            }

            var fullPath = Path.Combine(_environment.ContentRootPath, "wwwroot", filePath.TrimStart('/'));

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return Task.CompletedTask;
        }
    }
}
