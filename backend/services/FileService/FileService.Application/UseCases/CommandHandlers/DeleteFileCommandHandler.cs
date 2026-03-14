using FileService.Application.Services;
using FileService.Application.UseCases.Commands;
using FileService.Core.Abstractions;
using FileService.Core.Exceptions;
using MediatR;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace FileService.Application.UseCases.CommandHandlers;

public class DeleteFileCommandHandler : IRequestHandler<DeleteFileCommand>
{
    private readonly IProjectPermissionService _permissionService;
    private readonly IMinIOService _minioService;
    private readonly IFileMetadataRepository _fileRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<DeleteFileCommandHandler> _logger;

    public DeleteFileCommandHandler(
        IProjectPermissionService permissionService,
        IMinIOService minioService,
        IFileMetadataRepository fileRepository,
        IEventPublisher eventPublisher,
        ILogger<DeleteFileCommandHandler> logger)
    {
        _permissionService = permissionService;
        _minioService = minioService;
        _fileRepository = fileRepository;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task Handle(DeleteFileCommand request, CancellationToken cancellationToken)
    {
        var file = await _fileRepository.GetByIdAsync(request.FileId, includeDeleted: false, cancellationToken);
        if (file == null)
        {
            throw new System.IO.FileNotFoundException($"File with id {request.FileId} not found");
        }

        if (request.Permanent)
        {
            
            var canManage = await _permissionService.CanManageProjectAsync(request.ProjectId, request.UserId, cancellationToken);
            if (!canManage)
            {
                throw new FileAccessDeniedException($"User {request.UserId} does not have permission to permanently delete files in project {request.ProjectId}");
            }

            
            await _minioService.DeleteObjectAsync(file.MinIOObjectName, cancellationToken);

            
            await _fileRepository.DeleteAsync(file, cancellationToken);
        }
        else
        {
            
            var canEdit = await _permissionService.CanEditFilesAsync(request.ProjectId, request.UserId, cancellationToken);
            if (!canEdit)
            {
                throw new FileAccessDeniedException($"User {request.UserId} does not have permission to delete files in project {request.ProjectId}");
            }

            
            await _fileRepository.SoftDeleteAsync(request.FileId, cancellationToken);
        }

        
        var @event = new ProjectFileDeletedEvent
        {
            FileId = file.Id,
            ProjectId = file.ProjectId,
            Filename = file.FileName,
            Path = file.FilePath,
            DeletedBy = request.UserId,
            DeletedAt = DateTime.UtcNow
        };

        try
        {
            await _eventPublisher.PublishAsync(@event, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing ProjectFileDeletedEvent for file {FileId}", file.Id);
        }

        _logger.LogInformation(
            "File deleted: {FileId}, project {ProjectId}, user {UserId}, permanent: {Permanent}",
            request.FileId,
            request.ProjectId,
            request.UserId,
            request.Permanent);
    }
}


