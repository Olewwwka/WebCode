using FileService.Application.DTO;
using FileService.Application.Services;
using FileService.Application.UseCases.Commands;
using FileService.Core.Abstractions;
using FileService.Core.Constants;
using FileService.Core.Exceptions;
using MediatR;

namespace FileService.Application.UseCases.CommandHandlers;

public class GenerateUploadUrlCommandHandler : IRequestHandler<GenerateUploadUrlCommand, PresignedUrlDto>
{
    private readonly IProjectPermissionService _permissionService;
    private readonly IMinIOService _minioService;
    private readonly IFileMetadataRepository _fileRepository;
    private readonly ILogger<GenerateUploadUrlCommandHandler> _logger;

    public GenerateUploadUrlCommandHandler(
        IProjectPermissionService permissionService,
        IMinIOService minioService,
        IFileMetadataRepository fileRepository,
        ILogger<GenerateUploadUrlCommandHandler> logger)
    {
        _permissionService = permissionService;
        _minioService = minioService;
        _fileRepository = fileRepository;
        _logger = logger;
    }

    public async Task<PresignedUrlDto> Handle(GenerateUploadUrlCommand request, CancellationToken cancellationToken)
    {

        var canEdit = await _permissionService.CanEditFilesAsync(request.ProjectId, request.UserId, cancellationToken);
        if (!canEdit)
        {
            throw new FileAccessDeniedException($"User {request.UserId} does not have permission to upload files to project {request.ProjectId}");
        }


        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            throw new InvalidFileOperationException("File name cannot be empty");
        }

        if (request.FileName.IndexOfAny(ValidationConstants.InvalidFileNameChars) >= 0)
        {
            throw new InvalidFileOperationException($"File name contains invalid characters");
        }


        if (request.FileSize < 0 || request.FileSize > ValidationConstants.DefaultMaxFileSize)
        {
            throw new InvalidFileOperationException($"File size must be between 0 and {ValidationConstants.DefaultMaxFileSize} bytes");
        }


        var existingFile = await _fileRepository.GetByProjectAndPathAsync(request.ProjectId, request.FilePath, cancellationToken);
        Guid fileId;
        if (existingFile != null)
        {
            if (!request.Overwrite)
            {
                throw new InvalidFileOperationException($"File with path '{request.FilePath}' already exists");
            }
            fileId = existingFile.Id;
        }
        else
        {

            fileId = Guid.NewGuid();
        }


        var minioObjectName = $"projects/{request.ProjectId}/files/{request.FilePath}";


        var uploadUrl = await _minioService.GeneratePresignedPutUrlAsync(
            minioObjectName,
            request.ContentType,
            ValidationConstants.PresignedUrlExpirationMinutes,
            cancellationToken);

        _logger.LogInformation(
            "Generated upload URL for project {ProjectId}, file {FileName}, user {UserId}",
            request.ProjectId,
            request.FileName,
            request.UserId);

        return new PresignedUrlDto
        {
            UploadUrl = uploadUrl,
            FileId = fileId,
            ExpiresAt = DateTime.UtcNow.AddMinutes(ValidationConstants.PresignedUrlExpirationMinutes)
        };
    }
}

