using MediatR;
using ProjectService.Application.Services;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Exceptions;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class AdminChangeProjectOwnerCommandHandler : IRequestHandler<AdminChangeProjectOwnerCommand>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICacheService _cacheService;

    public AdminChangeProjectOwnerCommandHandler(
        IProjectRepository projectRepository,
        ICacheService cacheService)
    {
        _projectRepository = projectRepository;
        _cacheService = cacheService;
    }

    public async Task Handle(AdminChangeProjectOwnerCommand request, CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        project.OwnerId = request.NewOwnerId;
        
        await _projectRepository.UpdateAsync(project, cancellationToken);
        
        
        await _cacheService.RemoveAsync($"project:{request.ProjectId}", cancellationToken);
    }
}

