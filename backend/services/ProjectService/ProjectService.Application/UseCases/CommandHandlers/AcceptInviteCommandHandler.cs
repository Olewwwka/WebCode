using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Application.Services;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using ProjectService.Core.Exceptions;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class AcceptInviteCommandHandler : IRequestHandler<AcceptInviteCommand, ProjectMemberDto>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectInviteRepository _inviteRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ISignalRService _signalRService;

    public AcceptInviteCommandHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectInviteRepository inviteRepository,
        IProjectMemberRepository memberRepository,
        IProjectHistoryRepository historyRepository,
        IEventPublisher eventPublisher,
        ISignalRService signalRService)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _inviteRepository = inviteRepository;
        _memberRepository = memberRepository;
        _historyRepository = historyRepository;
        _eventPublisher = eventPublisher;
        _signalRService = signalRService;
    }

    public async Task<ProjectMemberDto> Handle(AcceptInviteCommand request, CancellationToken cancellationToken)
    {
        var invite = await _inviteRepository.GetByTokenAsync(request.Token, cancellationToken);
        if (invite == null)
        {
            throw new ProjectInviteExpiredException("Invalid or expired invite token");
        }

        if (invite.ExpiresAt < DateTime.UtcNow)
        {
            throw new ProjectInviteExpiredException("Invite token has expired");
        }

        if (invite.Status != ProjectInviteStatus.Invited)
        {
            throw new InvalidProjectOperationException($"Invite is already {invite.Status}");
        }

        var project = await _projectRepository.GetByIdAsync(invite.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {invite.ProjectId} not found");
        }

        var existingMember = await _memberRepository.GetByProjectAndUserIdAsync(invite.ProjectId, request.UserId, cancellationToken);
        if (existingMember != null)
        {
            throw new InvalidProjectOperationException($"User {request.UserId} is already a member of project {invite.ProjectId}");
        }

        var member = new ProjectMember
        {
            Id = Guid.NewGuid(),
            ProjectId = invite.ProjectId,
            UserId = request.UserId,
            Role = RolePermissionDefaults.RoleContributor,
            Permissions = RolePermissionDefaults.GetForRole(RolePermissionDefaults.RoleContributor),
            JoinedAt = DateTime.UtcNow
        };

        await _memberRepository.AddAsync(member, cancellationToken);

        invite.Status = ProjectInviteStatus.Accepted;
        invite.InviteeId = request.UserId;
        await _inviteRepository.UpdateAsync(invite, cancellationToken);

        await _signalRService.SendInviteStatusChangedAsync(invite.ProjectId, invite.Id, (int)invite.Status);

        var history = new ProjectHistory
        {
            Id = Guid.NewGuid(),
            ProjectId = invite.ProjectId,
            ActorId = request.UserId,
            Action = ProjectActions.AcceptedInvitation,
            Details = System.Text.Json.JsonSerializer.Serialize(new { InviteId = invite.Id }),
            CreatedAt = DateTime.UtcNow
        };
        await _historyRepository.AddAsync(history, cancellationToken);

        var @event = new ProjectMemberAddedEvent
        {
            ProjectId = invite.ProjectId,
            UserId = request.UserId,
            Role = member.Role,
            AddedBy = invite.InviterId,
            AddedAt = member.JoinedAt
        };
        await _eventPublisher.PublishAsync(@event, cancellationToken);
        await _signalRService.SendMemberAddedAsync(@event);

        var invitationAcceptedEvent = new ProjectInvitationAcceptedEvent
        {
            InviteId = invite.Id,
            ProjectId = invite.ProjectId,
            InviterId = invite.InviterId,
            InviteeId = request.UserId,
            ProjectName = project.Name,
            AcceptedAt = DateTime.UtcNow
        };
        await _eventPublisher.PublishAsync(invitationAcceptedEvent, cancellationToken);

        return _mapper.Map<ProjectMemberDto>(member);
    }
}
