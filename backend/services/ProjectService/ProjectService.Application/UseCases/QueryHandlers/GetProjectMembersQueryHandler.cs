using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Queries;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Exceptions;

namespace ProjectService.Application.UseCases.QueryHandlers;

public class GetProjectMembersQueryHandler : IRequestHandler<GetProjectMembersQuery, IEnumerable<ProjectMemberDto>>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectMemberRepository _memberRepository;
    private readonly IPermissionService _permissionService;

    public GetProjectMembersQueryHandler(
        IMapper mapper,
        IProjectRepository projectRepository,
        IProjectMemberRepository memberRepository,
        IPermissionService permissionService)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
        _memberRepository = memberRepository;
        _permissionService = permissionService;
    }

    public async Task<IEnumerable<ProjectMemberDto>> Handle(GetProjectMembersQuery request, CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(request.ProjectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {request.ProjectId} not found");
        }

        if (!project.IsPublic)
        {
            if (request.UserId.HasValue)
            {
                var isOwner = await _permissionService.IsOwnerAsync(request.ProjectId, request.UserId.Value, cancellationToken);
                if (!isOwner)
                {
                    var isMember = await _memberRepository.IsMemberAsync(request.ProjectId, request.UserId.Value, cancellationToken);
                    if (!isMember)
                    {
                        throw new ProjectAccessDeniedException($"User {request.UserId} does not have permission to view members of project {request.ProjectId}");
                    }
                }
            }
            else
            {
                throw new ProjectAccessDeniedException("User must be authenticated to view members of private project");
            }
        }

        var members = await _memberRepository.GetByProjectIdAsync(request.ProjectId, cancellationToken);

        return _mapper.Map<IEnumerable<ProjectMemberDto>>(members);
    }
}
