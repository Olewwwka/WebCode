global using FileNotFoundException = FileService.Core.Exceptions.FileNotFoundException;

using FileService.Application.DTO;
using FileService.Application.Services;
using FileService.Application.UseCases.Queries;
using FileService.Core.Abstractions;
using FileService.Core.Constants;
using FileService.Core.Exceptions;
using MediatR;

namespace FileService.Application.UseCases.QueryHandlers;

public class GetFileDownloadUrlQueryHandler : IRequestHandler<GetFileDownloadUrlQuery, DownloadUrlDto>
{
    private readonly IProjectPermissionService _permissionService;
    private readonly IMinIOService _minioService;
    private readonly IFileMetadataRepository _fileRepository;
    private readonly ILogger<GetFileDownloadUrlQueryHandler> _logger;

    public GetFileDownloadUrlQueryHandler(
        IProjectPermissionService permissionService,
        IMinIOService minioService,
        IFileMetadataRepository fileRepository,
        ILogger<GetFileDownloadUrlQueryHandler> logger)
    {
        _permissionService = permissionService;
        _minioService = minioService;
        _fileRepository = fileRepository;
        _logger = logger;
    }

    public async Task<DownloadUrlDto> Handle(GetFileDownloadUrlQuery request, CancellationToken cancellationToken)
    {
        
        var canView = await _permissionService.CanViewFilesAsync(request.ProjectId, request.UserId, cancellationToken);
        if (!canView)
        {
            throw new FileAccessDeniedException($"User {request.UserId} does not have permission to view files in project {request.ProjectId}");
        }

        
        var file = await _fileRepository.GetByIdAsync(request.FileId, includeDeleted: false, cancellationToken);
        if (file == null)
        {
            throw new FileNotFoundException($"File with id {request.FileId} not found");
        }

        
        var objectExists = await _minioService.ObjectExistsAsync(file.MinIOObjectName, cancellationToken);
        if (!objectExists)
        {
            throw new FileNotFoundException($"File not found in MinIO: {file.MinIOObjectName}");
        }

        
        var expirationSeconds = Math.Min(request.ExpiresInSeconds, ValidationConstants.DownloadUrlExpirationSeconds);
        var downloadUrl = await _minioService.GeneratePresignedGetUrlAsync(
            file.MinIOObjectName,
            expirationSeconds,
            cancellationToken);

        _logger.LogInformation(
            "Generated download URL for file {FileId}, project {ProjectId}, user {UserId}",
            request.FileId,
            request.ProjectId,
            request.UserId);

        return new DownloadUrlDto
        {
            DownloadUrl = downloadUrl,
            ExpiresAt = DateTime.UtcNow.AddSeconds(expirationSeconds)
        };
    }
}


