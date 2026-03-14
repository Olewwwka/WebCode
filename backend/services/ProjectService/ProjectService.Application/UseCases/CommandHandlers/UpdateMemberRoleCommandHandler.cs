using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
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

public class UpdateMemberRoleCommandHandler : IRequestHandler<UpdateMemberRoleCommand, ProjectMemberDto>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IPermissionService _permissionService;
    private readonly ISignalRService _signalRService;
    private readonly IEventPublisher _eventPublisher;

    public UpdateMemberRoleCommandHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectMemberRepository memberRepository,
        IProjectHistoryRepository historyRepository,
        IPermissionService permissionService,
        ISignalRService signalRService,
        IEventPublisher eventPublisher)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _memberRepository = memberRepository;
        _historyRepository = historyRepository;
        _permissionService = permissionService;
        _signalRService = signalRService;
        _eventPublisher = eventPublisher;
    }

    public async Task<ProjectMemberDto> Handle(UpdateMemberRoleCommand request, CancellationToken cancellationToken)
    {
        var isOwner = await _permissionService.IsOwnerAsync(request.ProjectId, request.UpdatedBy, cancellationToken);
        if (!isOwner)
        {
            throw new ProjectAccessDeniedException($"Only project owner can update member roles in project {request.ProjectId}");
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        if (project.OwnerId == request.UserId)
        {
            throw new InvalidProjectOperationException("Cannot change role of project owner");
        }

        var member = await _memberRepository.GetByProjectAndUserIdAsync(request.ProjectId, request.UserId, cancellationToken);
        if (member == null)
        {
            throw new ProjectMemberNotFoundException($"User {request.UserId} is not a member of project {request.ProjectId}");
        }

        var oldRole = member.Role;

        if (string.IsNullOrWhiteSpace(request.NewRole))
        {
            throw new InvalidProjectOperationException("Role cannot be empty");
        }

        var validRoles = new[] { RolePermissionDefaults.RoleAdmin, RolePermissionDefaults.RoleContributor, RolePermissionDefaults.RoleReader };
        if (!validRoles.Contains(request.NewRole))
        {
            throw new InvalidProjectOperationException($"Invalid role: {request.NewRole}. Valid roles are: {string.Join(", ", validRoles)}");
        }

        var newPermissions = RolePermissionDefaults.GetForRole(request.NewRole);

        member.Role = request.NewRole;
        member.Permissions = newPermissions;

        await _memberRepository.UpdateAsync(member, cancellationToken);

        var history = new ProjectHistory
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            ActorId = request.UpdatedBy,
            Action = ProjectActions.ChangedParticipantRole,
            Details = System.Text.Json.JsonSerializer.Serialize(new { UserId = request.UserId, OldRole = oldRole, NewRole = request.NewRole }),
            CreatedAt = DateTime.UtcNow
        };
        await _historyRepository.AddAsync(history, cancellationToken);

        var @event = new ProjectMemberRoleChangedEvent
        {
            ProjectId = request.ProjectId,
            UserId = request.UserId,
            OldRole = oldRole,
            NewRole = request.NewRole,
            UpdatedBy = request.UpdatedBy,
            UpdatedAt = DateTime.UtcNow
        };

        _ = Task.Run(async () =>
        {
            try
            {
                await _eventPublisher.PublishAsync(@event, cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error publishing event to RabbitMQ: {ex.Message}");
            }
        });

        try
        {
            await _signalRService.SendMemberRoleChangedAsync(@event);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending SignalR event: {ex.Message}");
        }

        return _mapper.Map<ProjectMemberDto>(member);
    }
}
