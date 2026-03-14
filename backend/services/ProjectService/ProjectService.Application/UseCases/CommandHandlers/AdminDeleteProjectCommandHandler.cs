using MediatR;
using ProjectService.Application.Services;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Exceptions;

namespace ProjectService.Application.UseCases.CommandHandlers;

public class AdminDeleteProjectCommandHandler : IRequestHandler<AdminDeleteProjectCommand>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICacheService _cacheService;

    public AdminDeleteProjectCommandHandler(
        IProjectRepository projectRepository,
        ICacheService cacheService)
    {
        _projectRepository = projectRepository;
        _cacheService = cacheService;
    }

    public async Task Handle(AdminDeleteProjectCommand request, CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: true, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        await _projectRepository.SoftDeleteAsync(request.ProjectId, cancellationToken);

        await _cacheService.RemoveAsync($"project:{project.Id}", cancellationToken);
        await _cacheService.RemoveByPatternAsync("projects:*", cancellationToken);
    }
}
