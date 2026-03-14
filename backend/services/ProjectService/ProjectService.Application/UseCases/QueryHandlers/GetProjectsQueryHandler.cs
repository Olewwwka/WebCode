using AutoMapper;
using MediatR;
using ProjectService.Application.DTO;
using ProjectService.Application.Services;
using ProjectService.Application.UseCases.Queries;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Entities;

namespace ProjectService.Application.UseCases.QueryHandlers;

public class GetProjectsQueryHandler : IRequestHandler<GetProjectsQuery, PagedResultDto<ProjectDto>>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;
    private readonly IPermissionService _permissionService;
    private readonly ICacheService _cacheService;

    public GetProjectsQueryHandler(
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

    public async Task<PagedResultDto<ProjectDto>> Handle(GetProjectsQuery request, CancellationToken cancellationToken)
    {
        var paging = new PagingOptions
        {
            Page = request.Page,
            PageSize = request.PageSize
        };

        PagedResult<Project> result;


        if (request.OwnerId.HasValue)
        {
            result = await _projectRepository.GetByOwnerIdAsync(request.OwnerId.Value, paging, cancellationToken);

            if (request.IsPublic.HasValue)
            {
                var filteredItems = result.Items.Where(p => p.IsPublic == request.IsPublic.Value).ToList();
                result = new PagedResult<Project>
                {
                    Items = filteredItems,
                    TotalCount = filteredItems.Count,
                    Page = result.Page,
                    PageSize = result.PageSize
                };
            }
        }

        else if (request.MemberId.HasValue)
        {
            result = await _projectRepository.GetByMemberIdAsync(request.MemberId.Value, paging, cancellationToken);

            if (request.IsPublic.HasValue)
            {
                var filteredItems = result.Items.Where(p => p.IsPublic == request.IsPublic.Value).ToList();
                result = new PagedResult<Project>
                {
                    Items = filteredItems,
                    TotalCount = filteredItems.Count,
                    Page = result.Page,
                    PageSize = result.PageSize
                };
            }
        }

        else if (!string.IsNullOrWhiteSpace(request.Search))
        {

            result = await _projectRepository.SearchAsync(request.Search, paging, cancellationToken);

            if (request.IsPublic.HasValue && !request.IsPublic.Value)
            {
                result = new PagedResult<Project>
                {
                    Items = new List<Project>(),
                    TotalCount = 0,
                    Page = request.Page,
                    PageSize = request.PageSize
                };
            }
        }

        else if (request.IsPublic.HasValue && request.IsPublic.Value)
        {
            result = await _projectRepository.GetPublicProjectsAsync(paging, cancellationToken);
        }

        else
        {
            result = new PagedResult<Project>
            {
                Items = new List<Project>(),
                TotalCount = 0,
                Page = request.Page,
                PageSize = request.PageSize
            };
        }

        var dto = _mapper.Map<PagedResultDto<ProjectDto>>(result);


        var cacheKey = $"projects:owner:{request.OwnerId}:member:{request.MemberId}:search:{request.Search}:public:{request.IsPublic}:page:{request.Page}:size:{request.PageSize}";
        await _cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(2), cancellationToken);

        return dto;
    }
}

