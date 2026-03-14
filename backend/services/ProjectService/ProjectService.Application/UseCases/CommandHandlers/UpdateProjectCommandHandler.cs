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

public class UpdateProjectCommandHandler : IRequestHandler<UpdateProjectCommand, ProjectDto>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IPermissionService _permissionService;
    private readonly IEventPublisher _eventPublisher;
    private readonly ISignalRService _signalRService;
    private readonly ICacheService _cacheService;

    public UpdateProjectCommandHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectHistoryRepository historyRepository,
        IPermissionService permissionService,
        IEventPublisher eventPublisher,
        ISignalRService signalRService,
        ICacheService cacheService)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _historyRepository = historyRepository;
        _permissionService = permissionService;
        _eventPublisher = eventPublisher;
        _signalRService = signalRService;
        _cacheService = cacheService;
    }

    public async Task<ProjectDto> Handle(UpdateProjectCommand request, CancellationToken cancellationToken)
    {
        var canManage = await _permissionService.CanManageProjectAsync(request.ProjectId, request.UpdatedBy, cancellationToken);
        if (!canManage)
        {
            throw new ProjectAccessDeniedException($"User {request.UpdatedBy} does not have permission to update project {request.ProjectId}");
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        var changes = new Dictionary<string, object>();

        if (request.Name != null && request.Name != project.Name)
        {
            changes["Name"] = new { Old = project.Name, New = request.Name };
            project.Name = request.Name;
        }

        if (request.Description != null && request.Description != project.Description)
        {
            changes["Description"] = new { Old = project.Description, New = request.Description };
            project.Description = request.Description;
        }

        if (request.Language.HasValue && request.Language.Value != project.Language)
        {
            changes["Language"] = new { Old = project.Language, New = request.Language.Value };
            project.Language = request.Language.Value;
        }

        if (request.IsPublic.HasValue && request.IsPublic.Value != project.IsPublic)
        {
            changes["IsPublic"] = new { Old = project.IsPublic, New = request.IsPublic.Value };
            project.IsPublic = request.IsPublic.Value;
        }

        project.UpdatedAt = DateTime.UtcNow;

        await _projectRepository.UpdateAsync(project, cancellationToken);

        if (changes.Any())
        {
            var history = new ProjectHistory
            {
                Id = Guid.NewGuid(),
                ProjectId = project.Id,
                ActorId = request.UpdatedBy,
                Action = ProjectActions.UpdatedProject,
                Details = System.Text.Json.JsonSerializer.Serialize(changes),
                CreatedAt = DateTime.UtcNow
            };
            await _historyRepository.AddAsync(history, cancellationToken);
        }

        var @event = new ProjectUpdatedEvent
        {
            ProjectId = project.Id,
            UpdatedBy = request.UpdatedBy,
            Name = request.Name,
            Description = request.Description,
            IsPublic = request.IsPublic,
            UpdatedAt = project.UpdatedAt
        };
        await _eventPublisher.PublishAsync(@event, cancellationToken);
        await _signalRService.SendProjectUpdatedAsync(@event);


        await _cacheService.RemoveAsync($"project:{project.Id}", cancellationToken);
        await _cacheService.RemoveByPatternAsync("projects:*", cancellationToken);

        return _mapper.Map<ProjectDto>(project);
    }
}

