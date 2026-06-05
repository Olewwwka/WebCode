using FileService.Application.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;

namespace FileService.Infrastructure.Services;

public class MinIOOptions
{
    public const string SectionName = "MinIO";
    
    public string Endpoint { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public bool UseSSL { get; set; } = false;
    public string BucketName { get; set; } = "project-files";
    public string Region { get; set; } = "us-east-1";
    public string PublicEndpoint { get; set; } = string.Empty;
}

public class MinIOService : IMinIOService, IDisposable
{
    private readonly IMinioClient _minioClient;
    private readonly IMinioClient _presignClient;
    private readonly MinIOOptions _options;
    private readonly ILogger<MinIOService> _logger;
    private readonly string _bucketName;

    public MinIOService(IOptions<MinIOOptions> options, ILogger<MinIOService> logger)
    {
        _options = options.Value;
        _logger = logger;
        _bucketName = _options.BucketName;

        _minioClient = new MinioClient()
            .WithEndpoint(_options.Endpoint)
            .WithCredentials(_options.AccessKey, _options.SecretKey)
            .WithSSL(_options.UseSSL)
            .Build();

        _presignClient = BuildPresignClient();

        _ = EnsureBucketExistsAsync();
    }

    public async Task EnsureBucketExistsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var existsArgs = new BucketExistsArgs()
                .WithBucket(_bucketName);
            
            var exists = await _minioClient.BucketExistsAsync(existsArgs, cancellationToken);
            
            if (!exists)
            {
                var makeBucketArgs = new MakeBucketArgs()
                    .WithBucket(_bucketName)
                    .WithLocation(_options.Region);
                
                await _minioClient.MakeBucketAsync(makeBucketArgs, cancellationToken);
                _logger.LogInformation("Created MinIO bucket: {BucketName}", _bucketName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ensuring MinIO bucket exists: {BucketName}", _bucketName);
            throw;
        }
    }

    public async Task<string> GeneratePresignedPutUrlAsync(
        string objectName,
        string contentType,
        int expirationMinutes = 15,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var args = new PresignedPutObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithExpiry(expirationMinutes * 60);

            return await _presignClient.PresignedPutObjectAsync(args);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating presigned PUT URL for object: {ObjectName}", objectName);
            throw;
        }
    }

    public async Task<string> GeneratePresignedGetUrlAsync(
        string objectName,
        int expirationSeconds = 60,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var args = new PresignedGetObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithExpiry(expirationSeconds);

            return await _presignClient.PresignedGetObjectAsync(args);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating presigned GET URL for object: {ObjectName}", objectName);
            throw;
        }
    }

    public async Task<bool> ObjectExistsAsync(string objectName, CancellationToken cancellationToken = default)
    {
        try
        {
            var args = new StatObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName);

            await _minioClient.StatObjectAsync(args, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Object does not exist: {ObjectName}", objectName);
            return false;
        }
    }

    public async Task<long> GetObjectSizeAsync(string objectName, CancellationToken cancellationToken = default)
    {
        try
        {
            var args = new StatObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName);

            var stat = await _minioClient.StatObjectAsync(args, cancellationToken);
            return stat.Size;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting object size: {ObjectName}", objectName);
            throw;
        }
    }

    public async Task DeleteObjectAsync(string objectName, CancellationToken cancellationToken = default)
    {
        try
        {
            var args = new RemoveObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName);

            await _minioClient.RemoveObjectAsync(args, cancellationToken);
            _logger.LogInformation("Deleted object from MinIO: {ObjectName}", objectName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting object from MinIO: {ObjectName}", objectName);
            throw;
        }
    }

    public async Task CopyObjectAsync(
        string sourceObjectName,
        string destinationObjectName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var copySourceArgs = new CopySourceObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(sourceObjectName);

            var copyArgs = new CopyObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(destinationObjectName)
                .WithCopyObjectSource(copySourceArgs);

            await _minioClient.CopyObjectAsync(copyArgs, cancellationToken);
            
            
            await DeleteObjectAsync(sourceObjectName, cancellationToken);
            
            _logger.LogInformation(
                "Copied object in MinIO: {SourceObjectName} -> {DestinationObjectName}",
                sourceObjectName,
                destinationObjectName);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error copying object in MinIO: {SourceObjectName} -> {DestinationObjectName}",
                sourceObjectName,
                destinationObjectName);
            throw;
        }
    }

    public async Task PutObjectAsync(
        string objectName,
        Stream data,
        string contentType,
        long size,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var putObjectArgs = new PutObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithStreamData(data)
                .WithObjectSize(size)
                .WithContentType(contentType);

            await _minioClient.PutObjectAsync(putObjectArgs, cancellationToken);
            
            _logger.LogInformation("Uploaded object to MinIO: {ObjectName}, size: {Size} bytes", objectName, size);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading object to MinIO: {ObjectName}", objectName);
            throw;
        }
    }

    public void Dispose()
    {
        _minioClient?.Dispose();
        _presignClient?.Dispose();
    }

    private IMinioClient BuildPresignClient()
    {
        if (string.IsNullOrWhiteSpace(_options.PublicEndpoint))
        {
            return _minioClient;
        }

        if (!Uri.TryCreate(_options.PublicEndpoint, UriKind.Absolute, out var publicBase))
        {
            return _minioClient;
        }

        return new MinioClient()
            .WithEndpoint(publicBase.Host, publicBase.IsDefaultPort ? (publicBase.Scheme == "https" ? 443 : 80) : publicBase.Port)
            .WithCredentials(_options.AccessKey, _options.SecretKey)
            .WithSSL(publicBase.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            .Build();
    }
}
