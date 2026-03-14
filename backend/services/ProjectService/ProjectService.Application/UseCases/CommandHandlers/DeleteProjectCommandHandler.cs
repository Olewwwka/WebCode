using MediatR;
using ProjectService.Application.Services;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using ProjectService.Core.Exceptions;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class DeleteProjectCommandHandler : IRequestHandler<DeleteProjectCommand, Unit>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IPermissionService _permissionService;
    private readonly IEventPublisher _eventPublisher;
    private readonly ICacheService _cacheService;

    public DeleteProjectCommandHandler(
        IProjectRepository projectRepository,
        IProjectHistoryRepository historyRepository,
        IPermissionService permissionService,
        IEventPublisher eventPublisher,
        ICacheService cacheService)
    {
        _projectRepository = projectRepository;
        _historyRepository = historyRepository;
        _permissionService = permissionService;
        _eventPublisher = eventPublisher;
        _cacheService = cacheService;
    }

    public async Task<Unit> Handle(DeleteProjectCommand request, CancellationToken cancellationToken)
    {
        var isOwner = await _permissionService.IsOwnerAsync(request.ProjectId, request.DeletedBy, cancellationToken);
        if (!isOwner)
        {
            throw new ProjectAccessDeniedException($"Only project owner can delete project {request.ProjectId}");
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        await _projectRepository.SoftDeleteAsync(request.ProjectId, cancellationToken);

        var history = new ProjectHistory
        {
            Id = Guid.NewGuid(),
            ProjectId = project.Id,
            ActorId = request.DeletedBy,
            Action = ProjectActions.DeletedProject,
            Details = System.Text.Json.JsonSerializer.Serialize(new { Name = project.Name }),
            CreatedAt = DateTime.UtcNow
        };
        await _historyRepository.AddAsync(history, cancellationToken);

        var @event = new ProjectDeletedEvent
        {
            ProjectId = project.Id,
            DeletedBy = request.DeletedBy,
            DeletedAt = DateTime.UtcNow
        };
        await _eventPublisher.PublishAsync(@event, cancellationToken);


        await _cacheService.RemoveAsync($"project:{project.Id}", cancellationToken);
        await _cacheService.RemoveByPatternAsync("projects:*", cancellationToken);

        return Unit.Value;
    }
}

