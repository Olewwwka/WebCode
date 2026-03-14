using MediatR;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Application.Services;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using ProjectService.Core.Exceptions;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class RemoveProjectMemberCommandHandler : IRequestHandler<RemoveProjectMemberCommand, Unit>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IPermissionService _permissionService;
    private readonly IEventPublisher _eventPublisher;
    private readonly ISignalRService _signalRService;

    public RemoveProjectMemberCommandHandler(
        IProjectRepository projectRepository,
        IProjectMemberRepository memberRepository,
        IProjectHistoryRepository historyRepository,
        IPermissionService permissionService,
        IEventPublisher eventPublisher,
        ISignalRService signalRService)
    {
        _projectRepository = projectRepository;
        _memberRepository = memberRepository;
        _historyRepository = historyRepository;
        _permissionService = permissionService;
        _eventPublisher = eventPublisher;
        _signalRService = signalRService;
    }

    public async Task<Unit> Handle(RemoveProjectMemberCommand request, CancellationToken cancellationToken)
    {
        var canManage = await _permissionService.CanManageMembersAsync(request.ProjectId, request.RemovedBy, cancellationToken);
        if (!canManage)
        {
            throw new ProjectAccessDeniedException($"User {request.RemovedBy} does not have permission to remove members from project {request.ProjectId}");
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        if (project.OwnerId == request.UserId)
        {
            throw new InvalidProjectOperationException("Cannot remove project owner");
        }


        if (request.UserId == request.RemovedBy)
        {
            throw new InvalidProjectOperationException("Cannot remove yourself from the project");
        }

        var member = await _memberRepository.GetByProjectAndUserIdAsync(request.ProjectId, request.UserId, cancellationToken);
        if (member == null)
        {
            throw new ProjectMemberNotFoundException($"User {request.UserId} is not a member of project {request.ProjectId}");
        }

        await _memberRepository.RemoveAsync(member.Id, cancellationToken);

        var history = new ProjectHistory
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            ActorId = request.RemovedBy,
            Action = ProjectActions.RemovedFromProject,
            Details = System.Text.Json.JsonSerializer.Serialize(new { UserId = request.UserId, Role = member.Role }),
            CreatedAt = DateTime.UtcNow
        };
        await _historyRepository.AddAsync(history, cancellationToken);

        var @event = new ProjectMemberRemovedEvent
        {
            ProjectId = request.ProjectId,
            UserId = request.UserId,
            RemovedBy = request.RemovedBy,
            RemovedAt = DateTime.UtcNow
        };
        await _eventPublisher.PublishAsync(@event, cancellationToken);
        await _signalRService.SendMemberRemovedAsync(@event);

        return Unit.Value;
    }
}

