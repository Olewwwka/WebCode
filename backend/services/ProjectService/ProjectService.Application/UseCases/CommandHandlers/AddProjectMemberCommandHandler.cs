using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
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

public class AddProjectMemberCommandHandler : IRequestHandler<AddProjectMemberCommand, ProjectMemberDto>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IPermissionService _permissionService;
    private readonly IEventPublisher _eventPublisher;
    private readonly ISignalRService _signalRService;

    public AddProjectMemberCommandHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectMemberRepository memberRepository,
        IProjectHistoryRepository historyRepository,
        IPermissionService permissionService,
        IEventPublisher eventPublisher,
        ISignalRService signalRService)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _memberRepository = memberRepository;
        _historyRepository = historyRepository;
        _permissionService = permissionService;
        _eventPublisher = eventPublisher;
        _signalRService = signalRService;
    }

    public async Task<ProjectMemberDto> Handle(AddProjectMemberCommand request, CancellationToken cancellationToken)
    {
        var canManage = await _permissionService.CanManageMembersAsync(request.ProjectId, request.AddedBy, cancellationToken);
        if (!canManage)
        {
            throw new ProjectAccessDeniedException($"User {request.AddedBy} does not have permission to add members to project {request.ProjectId}");
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        var existingMember = await _memberRepository.GetByProjectAndUserIdAsync(request.ProjectId, request.UserId, cancellationToken);
        if (existingMember != null)
        {
            throw new InvalidProjectOperationException($"User {request.UserId} is already a member of project {request.ProjectId}");
        }

        var permissions = RolePermissionDefaults.GetForRole(request.Role);

        var member = new ProjectMember
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            UserId = request.UserId,
            Role = request.Role,
            Permissions = permissions,
            JoinedAt = DateTime.UtcNow
        };

        await _memberRepository.AddAsync(member, cancellationToken);

        var history = new ProjectHistory
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            ActorId = request.AddedBy,
            Action = ProjectActions.AddedToProject,
            Details = System.Text.Json.JsonSerializer.Serialize(new { UserId = request.UserId, Role = request.Role }),
            CreatedAt = DateTime.UtcNow
        };
        await _historyRepository.AddAsync(history, cancellationToken);

        var @event = new ProjectMemberAddedEvent
        {
            ProjectId = request.ProjectId,
            UserId = request.UserId,
            Role = request.Role,
            AddedBy = request.AddedBy,
            AddedAt = member.JoinedAt
        };
        await _eventPublisher.PublishAsync(@event, cancellationToken);
        await _signalRService.SendMemberAddedAsync(@event);

        return _mapper.Map<ProjectMemberDto>(member);
    }
}

