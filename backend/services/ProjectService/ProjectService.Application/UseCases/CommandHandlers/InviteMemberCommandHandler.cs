using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using ProjectService.Core.Exceptions;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;
using System.Security.Cryptography;
using System.Text;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class InviteMemberCommandHandler : IRequestHandler<InviteMemberCommand, ProjectInviteDto>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectInviteRepository _inviteRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IPermissionService _permissionService;
    private readonly IEventPublisher _eventPublisher;

    public InviteMemberCommandHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectInviteRepository inviteRepository,
        IProjectMemberRepository memberRepository,
        IProjectHistoryRepository historyRepository,
        IPermissionService permissionService,
        IEventPublisher eventPublisher)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _inviteRepository = inviteRepository;
        _memberRepository = memberRepository;
        _historyRepository = historyRepository;
        _permissionService = permissionService;
        _eventPublisher = eventPublisher;
    }

    public async Task<ProjectInviteDto> Handle(InviteMemberCommand request, CancellationToken cancellationToken)
    {
        var canManage = await _permissionService.CanManageMembersAsync(request.ProjectId, request.InviterId, cancellationToken);
        if (!canManage)
        {
            throw new ProjectAccessDeniedException($"User {request.InviterId} does not have permission to invite members to project {request.ProjectId}");
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        var token = GenerateInviteToken();


        var existingMember = await _memberRepository.GetByProjectAndUserIdAsync(request.ProjectId, request.InviteeId, cancellationToken);
        if (existingMember != null)
        {
            throw new InvalidProjectOperationException($"User {request.InviteeId} is already a member of project {request.ProjectId}");
        }


        var existingInvite = await _inviteRepository.GetByProjectAndInviteeIdAsync(request.ProjectId, request.InviteeId, cancellationToken);
        if (existingInvite != null && existingInvite.Status == ProjectInviteStatus.Invited && existingInvite.ExpiresAt > DateTime.UtcNow)
        {
            throw new InvalidProjectOperationException($"User {request.InviteeId} already has an active invitation to project {request.ProjectId}");
        }

        var invite = new ProjectInvite
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            InviterId = request.InviterId,
            InviteeId = request.InviteeId,
            InviteeEmail = string.Empty, 
            Token = token,
            Status = ProjectInviteStatus.Invited,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            SentAt = DateTime.UtcNow
        };

        await _inviteRepository.AddAsync(invite, cancellationToken);

        var history = new ProjectHistory
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            ActorId = request.InviterId,
            Action = ProjectActions.InvitedToProject,
            Details = System.Text.Json.JsonSerializer.Serialize(new { InviteeId = request.InviteeId }),
            CreatedAt = DateTime.UtcNow
        };
        await _historyRepository.AddAsync(history, cancellationToken);


        var invitationEvent = new ProjectInvitationCreatedEvent
        {
            InviteId = invite.Id,
            ProjectId = invite.ProjectId,
            InviterId = invite.InviterId,
            InviteeEmail = string.Empty, 
            InviteeId = invite.InviteeId, 
            ProjectName = project.Name,
            Token = invite.Token,
            CreatedAt = invite.SentAt
        };
        await _eventPublisher.PublishAsync(invitationEvent, cancellationToken);

        return _mapper.Map<ProjectInviteDto>(invite);
    }

    private string GenerateInviteToken()
    {
        var bytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").Replace("=", "");
    }
}

