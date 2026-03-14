using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.Services;
using ProjectService.Application.UseCases.Queries;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Exceptions;

namespace ProjectService.Application.UseCases.QueryHandlers;

public class GetProjectByIdQueryHandler : IRequestHandler<GetProjectByIdQuery, ProjectDto?>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IPermissionService _permissionService;
    private readonly ICacheService _cacheService;

    public GetProjectByIdQueryHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IPermissionService permissionService,
        ICacheService cacheService)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _permissionService = permissionService;
        _cacheService = cacheService;
    }

    public async Task<ProjectDto?> Handle(GetProjectByIdQuery request, CancellationToken cancellationToken)
    {

        var cacheKey = $"project:{request.ProjectId}";
        var cached = await _cacheService.GetAsync<ProjectDto>(cacheKey, cancellationToken);
        if (cached != null)
        {

            if (!request.IsAdmin && request.UserId.HasValue)
            {
                var canView = await _permissionService.CanViewProjectAsync(request.ProjectId, request.UserId.Value, cancellationToken);
                if (!canView)
                {
                    throw new ProjectAccessDeniedException($"User {request.UserId} does not have permission to view project {request.ProjectId}");
                }
            }
            return cached;
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);

        if (project == null)
        {
            return null;
        }


        if (!request.IsAdmin)
        {

            if (request.UserId.HasValue)
            {
                var canView = await _permissionService.CanViewProjectAsync(request.ProjectId, request.UserId.Value, cancellationToken);
                if (!canView)
                {
                    throw new ProjectAccessDeniedException($"User {request.UserId} does not have permission to view project {request.ProjectId}");
                }
            }
            else
            {

                if (!project.IsPublic)
                {
                    throw new ProjectAccessDeniedException("Project is not public and user is not authenticated");
                }
            }
        }

        var dto = _mapper.Map<ProjectDto>(project);


        await _cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(5), cancellationToken);

        return dto;
    }
}

