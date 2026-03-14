using MediatR;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Application.Services;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using ProjectService.Core.Exceptions;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class DeclineInviteCommandHandler : IRequestHandler<DeclineInviteCommand>
{
    private readonly IProjectInviteRepository _inviteRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ISignalRService _signalRService;

    public DeclineInviteCommandHandler(
        IProjectInviteRepository inviteRepository,
        IProjectRepository projectRepository,
        IEventPublisher eventPublisher,
        ISignalRService signalRService)
    {
        _inviteRepository = inviteRepository;
        _projectRepository = projectRepository;
        _eventPublisher = eventPublisher;
        _signalRService = signalRService;
    }

    public async Task Handle(DeclineInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await _inviteRepository.GetByIdAsync(request.InviteId, cancellationToken);
        if (invite == null)
        {
            throw new ProjectNotFoundException($"Invite with id {request.InviteId} not found");
        }




        if (invite.InviteeId.HasValue && invite.InviteeId.Value != request.UserId)
        {
            throw new ProjectAccessDeniedException($"User {request.UserId} does not have permission to decline invite {request.InviteId}");
        }


        if (!invite.InviteeId.HasValue)
        {
            invite.InviteeId = request.UserId;
        }

        if (invite.Status != ProjectInviteStatus.Invited)
        {
            throw new InvalidProjectOperationException($"Invite is already {invite.Status}");
        }

        invite.Status = ProjectInviteStatus.Declined;
        await _inviteRepository.UpdateAsync(invite, cancellationToken);


        await _signalRService.SendInviteStatusChangedAsync(invite.ProjectId, invite.Id, (int)invite.Status);


        var project = await _projectRepository.GetByIdAsync(invite.ProjectId, includeDeleted: false, cancellationToken);
        if (project != null && invite.InviteeId.HasValue)
        {
            var invitationDeclinedEvent = new ProjectInvitationDeclinedEvent
            {
                InviteId = invite.Id,
                ProjectId = invite.ProjectId,
                InviterId = invite.InviterId,
                InviteeId = invite.InviteeId.Value,
                ProjectName = project.Name,
                DeclinedAt = DateTime.UtcNow
            };
            await _eventPublisher.PublishAsync(invitationDeclinedEvent, cancellationToken);
        }
    }
}

