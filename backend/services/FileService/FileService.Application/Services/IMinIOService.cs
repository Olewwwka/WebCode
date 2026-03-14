namespace FileService.Application.Services;

public interface IMinIOService
{
    Task<string> GeneratePresignedPutUrlAsync(
        string objectName,
        string contentType,
        int expirationMinutes = 15,
        CancellationToken cancellationToken = default);
    
    Task<string> GeneratePresignedGetUrlAsync(
        string objectName,
        int expirationSeconds = 60,
        CancellationToken cancellationToken = default);
    
    Task<bool> ObjectExistsAsync(string objectName, CancellationToken cancellationToken = default);
    
    Task<long> GetObjectSizeAsync(string objectName, CancellationToken cancellationToken = default);
    
    Task DeleteObjectAsync(string objectName, CancellationToken cancellationToken = default);
    
    Task CopyObjectAsync(
        string sourceObjectName,
        string destinationObjectName,
        CancellationToken cancellationToken = default);
    
    Task PutObjectAsync(
        string objectName,
        Stream data,
        string contentType,
        long size,
        CancellationToken cancellationToken = default);
    
    Task EnsureBucketExistsAsync(CancellationToken cancellationToken = default);
}


