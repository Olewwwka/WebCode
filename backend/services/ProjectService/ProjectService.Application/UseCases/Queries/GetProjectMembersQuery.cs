using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Queries;

public record GetProjectMembersQuery(
    Guid ProjectId,
    Guid? UserId = null
) : IRequest<IEnumerable<ProjectMemberDto>>;

