using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Queries;

public record GetProjectsQuery(
    Guid? OwnerId,
    Guid? MemberId,
    string? Search,
    bool? IsPublic,
    int Page = 1,
    int PageSize = 20
) : IRequest<PagedResultDto<ProjectDto>>;

