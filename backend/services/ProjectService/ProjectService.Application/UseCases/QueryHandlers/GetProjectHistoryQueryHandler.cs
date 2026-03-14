using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Queries;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Exceptions;

namespace ProjectService.Application.UseCases.QueryHandlers;

public class GetProjectHistoryQueryHandler : IRequestHandler<GetProjectHistoryQuery, IEnumerable<ProjectHistoryDto>>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectHistoryRepository _historyRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IPermissionService _permissionService;

    public GetProjectHistoryQueryHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectHistoryRepository historyRepository,
        IProjectMemberRepository memberRepository,
        IPermissionService permissionService)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _historyRepository = historyRepository;
        _memberRepository = memberRepository;
        _permissionService = permissionService;
    }

    public async Task<IEnumerable<ProjectHistoryDto>> Handle(GetProjectHistoryQuery request, CancellationToken cancellationToken)
    {

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }


        if (request.UserId.HasValue)
        {

            var isOwner = await _permissionService.IsOwnerAsync(request.ProjectId, request.UserId.Value, cancellationToken);
            if (!isOwner)
            {
                var isMember = await _memberRepository.IsMemberAsync(request.ProjectId, request.UserId.Value, cancellationToken);
                if (!isMember)
                {
                    throw new ProjectAccessDeniedException($"User {request.UserId} does not have permission to view history of project {request.ProjectId}");
                }
            }
        }
        else
        {

            throw new ProjectAccessDeniedException("User must be authenticated to view project history");
        }


        var limit = Math.Min(request.Limit, 100);


        var history = await _historyRepository.GetByProjectIdAsync(request.ProjectId, limit, cancellationToken);

        return _mapper.Map<IEnumerable<ProjectHistoryDto>>(history);
    }
}

