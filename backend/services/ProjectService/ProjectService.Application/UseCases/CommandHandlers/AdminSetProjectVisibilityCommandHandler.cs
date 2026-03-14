using MediatR;
using ProjectService.Application.Services;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Exceptions;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class AdminSetProjectVisibilityCommandHandler : IRequestHandler<AdminSetProjectVisibilityCommand>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICacheService _cacheService;

    public AdminSetProjectVisibilityCommandHandler(
        IProjectRepository projectRepository,
        ICacheService cacheService)
    {
        _projectRepository = projectRepository;
        _cacheService = cacheService;
    }

    public async Task Handle(AdminSetProjectVisibilityCommand request, CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        project.IsPublic = request.IsPublic;
        
        await _projectRepository.UpdateAsync(project, cancellationToken);
        
        await _cacheService.RemoveAsync($"project:{request.ProjectId}", cancellationToken);
    }
}

