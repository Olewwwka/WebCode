using MediatR;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Exceptions;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class SendProjectNotificationCommandHandler : IRequestHandler<SendProjectNotificationCommand, Unit>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IPermissionService _permissionService;
    private readonly IEventPublisher _eventPublisher;

    public SendProjectNotificationCommandHandler(
        IProjectRepository projectRepository,
        IProjectMemberRepository memberRepository,
        IPermissionService permissionService,
        IEventPublisher eventPublisher)
    {
        _projectRepository = projectRepository;
        _memberRepository = memberRepository;
        _permissionService = permissionService;
        _eventPublisher = eventPublisher;
    }

    public async Task<Unit> Handle(SendProjectNotificationCommand request, CancellationToken cancellationToken)
    {
        var isOwner = await _permissionService.IsOwnerAsync(request.ProjectId, request.SenderId, cancellationToken);
        if (!isOwner)
        {
            var member = await _memberRepository.GetByProjectAndUserIdAsync(request.ProjectId, request.SenderId, cancellationToken);
            if (member == null || member.Role != "Admin")
            {
                throw new ProjectAccessDeniedException($"User {request.SenderId} does not have permission to send notifications for project {request.ProjectId}");
            }
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        var members = await _memberRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);
        var recipientIds = members
            .Select(m => m.UserId)
            .Where(id => id != request.SenderId)
            .ToList();

        if (project.OwnerId != request.SenderId && !recipientIds.Contains(project.OwnerId))
        {
            recipientIds.Add(project.OwnerId);
        }

        if (!recipientIds.Any())
        {
            return Unit.Value;
        }

        var @event = new ProjectBroadcastNotificationEvent
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            SenderId = request.SenderId,
            SenderName = "",
            Title = request.Title,
            Message = request.Message,
            RecipientIds = recipientIds,
            SentAt = DateTime.UtcNow
        };

        await _eventPublisher.PublishAsync(@event, cancellationToken);

        return Unit.Value;
    }
}
