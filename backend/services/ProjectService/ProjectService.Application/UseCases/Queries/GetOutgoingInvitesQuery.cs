using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Queries;

public record GetOutgoingInvitesQuery(
    Guid UserId,
    Guid? ProjectId = null
) : IRequest<IEnumerable<ProjectInviteDto>>;


