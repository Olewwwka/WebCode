using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, ProjectDto>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IEventPublisher _eventPublisher;

    public CreateProjectCommandHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectMemberRepository memberRepository,
        IProjectHistoryRepository historyRepository,
        IEventPublisher eventPublisher)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _memberRepository = memberRepository;
        _historyRepository = historyRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task<ProjectDto> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var project = _mapper.Map<Project>(request);
        await _projectRepository.AddAsync(project, cancellationToken);

        var ownerMember = new ProjectMember
        {
            Id = Guid.NewGuid(),
            ProjectId = project.Id,
            UserId = request.OwnerId,
            Role = "Admin",
            Permissions = ProjectMemberPermissions.FullAccess,
            JoinedAt = DateTime.UtcNow
        };
        await _memberRepository.AddAsync(ownerMember, cancellationToken);

        var history = new ProjectHistory
        {
            Id = Guid.NewGuid(),
            ProjectId = project.Id,
            ActorId = request.OwnerId,
            Action = ProjectActions.CreatedProject,
            Details = System.Text.Json.JsonSerializer.Serialize(new { Name = project.Name }),
            CreatedAt = DateTime.UtcNow
        };
        await _historyRepository.AddAsync(history, cancellationToken);

        var @event = new ProjectCreatedEvent
        {
            ProjectId = project.Id,
            OwnerId = project.OwnerId,
            Name = project.Name,
            Description = project.Description,
            Language = project.Language.ToString(),
            IsPublic = project.IsPublic,
            CreatedAt = project.CreatedAt
        };
        await _eventPublisher.PublishAsync(@event, cancellationToken);

        return _mapper.Map<ProjectDto>(project);
    }
}

