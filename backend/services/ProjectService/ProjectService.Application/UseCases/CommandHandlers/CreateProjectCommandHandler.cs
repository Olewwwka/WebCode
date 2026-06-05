using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;
using Microsoft.Extensions.Logging;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, ProjectDto>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly IProjectFileBootstrapService _projectFileBootstrapService;
    private readonly ILogger<CreateProjectCommandHandler> _logger;

    public CreateProjectCommandHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectMemberRepository memberRepository,
        IProjectHistoryRepository historyRepository,
        IEventPublisher eventPublisher,
        IProjectFileBootstrapService projectFileBootstrapService,
        ILogger<CreateProjectCommandHandler> logger)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _memberRepository = memberRepository;
        _historyRepository = historyRepository;
        _eventPublisher = eventPublisher;
        _projectFileBootstrapService = projectFileBootstrapService;
        _logger = logger;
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

        try
        {
            await _projectFileBootstrapService.CreateInitialFilesAsync(
                project.Id,
                request.OwnerId,
                project.Language.ToString(),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to create initial files synchronously for project {ProjectId}",
                project.Id);
        }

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

        using (var publishCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            publishCts.CancelAfter(TimeSpan.FromSeconds(2));

            try
            {
                await _eventPublisher.PublishAsync(@event, publishCts.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "Timed out publishing ProjectCreatedEvent for project {ProjectId}",
                    project.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to publish ProjectCreatedEvent for project {ProjectId}",
                    project.Id);
            }
        }

        return _mapper.Map<ProjectDto>(project);
    }
}
