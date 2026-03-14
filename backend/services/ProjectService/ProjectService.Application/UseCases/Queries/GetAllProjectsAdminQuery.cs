using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Queries;

public record GetAllProjectsAdminQuery(
    string? Search,
    bool IncludeDeleted,
    int Page = 1,
    int PageSize = 20
) : IRequest<PagedResultDto<ProjectDto>>;
