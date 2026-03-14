global using Microsoft.Extensions.Logging;
using AutoMapper;
using FileService.Application.DTO;
using FileService.Application.Services;
using FileService.Application.UseCases.Commands;
using FileService.Core.Abstractions;
using FileService.Core.Entities;
using FileService.Core.Exceptions;
using MediatR;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace FileService.Application.UseCases.CommandHandlers;

public class CompleteFileUploadCommandHandler : IRequestHandler<CompleteFileUploadCommand, FileMetadataDto>
{
    private readonly IProjectPermissionService _permissionService;
    private readonly IMinIOService _minioService;
    private readonly IFileMetadataRepository _fileRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly IMapper _mapper;
    private readonly ILogger<CompleteFileUploadCommandHandler> _logger;

    public CompleteFileUploadCommandHandler(
        IProjectPermissionService permissionService,
        IMinIOService minioService,
        IFileMetadataRepository fileRepository,
        IEventPublisher eventPublisher,
        IMapper mapper,
        ILogger<CompleteFileUploadCommandHandler> logger)
    {
        _permissionService = permissionService;
        _minioService = minioService;
        _fileRepository = fileRepository;
        _eventPublisher = eventPublisher;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<FileMetadataDto> Handle(CompleteFileUploadCommand request, CancellationToken cancellationToken)
    {
        
        var canEdit = await _permissionService.CanEditFilesAsync(request.ProjectId, request.UserId, cancellationToken);
        if (!canEdit)
        {
            throw new FileAccessDeniedException($"User {request.UserId} does not have permission to upload files to project {request.ProjectId}");
        }

        
        var objectExists = await _minioService.ObjectExistsAsync(request.MinIOObjectName, cancellationToken);
        if (!objectExists)
        {
            throw new Core.Exceptions.FileNotFoundException($"File not found in MinIO: {request.MinIOObjectName}");
        }

        
        var actualSize = await _minioService.GetObjectSizeAsync(request.MinIOObjectName, cancellationToken);
        if (actualSize != request.FileSize)
        {
            throw new InvalidFileOperationException($"File size mismatch. Expected: {request.FileSize}, Actual: {actualSize}");
        }

        
        
        var parts = request.MinIOObjectName.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            throw new InvalidFileOperationException($"Invalid MinIO object name format: {request.MinIOObjectName}");
        }

        var filePath = string.Join("/", parts.Skip(3)); 
        var fileName = Path.GetFileName(filePath);

        
        var existingFile = await _fileRepository.GetByProjectAndPathAsync(request.ProjectId, filePath, cancellationToken);
        FileMetadata fileMetadata;

        if (existingFile != null)
        {
            if (!request.Overwrite)
            {
                throw new InvalidFileOperationException($"File with path '{filePath}' already exists");
            }

            if (existingFile.Id != request.FileId)
            {
                
                throw new InvalidFileOperationException($"File id mismatch for overwrite. Expected {existingFile.Id}, got {request.FileId}");
            }

            existingFile.MinIOObjectName = request.MinIOObjectName;
            existingFile.FileType = request.FileType;
            existingFile.FileSize = request.FileSize;
            existingFile.UploadedBy = request.UserId;
            existingFile.UploadedAt = DateTime.UtcNow;
            existingFile.LastModifiedAt = DateTime.UtcNow;

            fileMetadata = existingFile;
            await _fileRepository.UpdateAsync(existingFile, cancellationToken);
        }
        else
        {
            
            fileMetadata = new FileMetadata
            {
                Id = request.FileId,
                ProjectId = request.ProjectId,
                FileName = fileName,
                FilePath = filePath,
                MinIOObjectName = request.MinIOObjectName,
                FileType = request.FileType,
                FileSize = request.FileSize,
                UploadedBy = request.UserId,
                UploadedAt = DateTime.UtcNow,
                LastModifiedAt = DateTime.UtcNow
            };

            await _fileRepository.AddAsync(fileMetadata, cancellationToken);
        }

        
        var @event = new ProjectFileAddedEvent
        {
            FileId = fileMetadata.Id,
            ProjectId = fileMetadata.ProjectId,
            Filename = fileMetadata.FileName,
            Path = fileMetadata.FilePath,
            Size = fileMetadata.FileSize,
            UploaderId = fileMetadata.UploadedBy,
            CreatedAt = fileMetadata.UploadedAt
        };

        try
        {
            await _eventPublisher.PublishAsync(@event, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing ProjectFileAddedEvent for file {FileId}", fileMetadata.Id);
            
        }

        _logger.LogInformation(
            "File upload completed: {FileId}, project {ProjectId}, user {UserId}, size {FileSize}",
            fileMetadata.Id,
            request.ProjectId,
            request.UserId,
            request.FileSize);

        return _mapper.Map<FileMetadataDto>(fileMetadata);
    }
}


