using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Queries;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;

namespace ProjectService.Application.UseCases.QueryHandlers;

public class GetAllProjectsAdminQueryHandler : IRequestHandler<GetAllProjectsAdminQuery, PagedResultDto<ProjectDto>>
{
    private readonly IMapper _mapper;
    private readonly IProjectRepository _projectRepository;

    public GetAllProjectsAdminQueryHandler(IMapper mapper, IProjectRepository projectRepository)
    {
        _mapper = mapper;
        _projectRepository = projectRepository;
    }

    public async Task<PagedResultDto<ProjectDto>> Handle(GetAllProjectsAdminQuery request, CancellationToken cancellationToken)
    {
        var paging = new PagingOptions
        {
            Page = request.Page,
            PageSize = request.PageSize
        };

        var result = await _projectRepository.GetAllAsync(
            request.Search, 
            request.IncludeDeleted, 
            paging, 
            cancellationToken);

        return _mapper.Map<PagedResultDto<ProjectDto>>(result);
    }
}
