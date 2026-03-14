using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Queries;

public record GetIncomingInvitesQuery(
    Guid UserId,
    string? UserEmail = null
) : IRequest<IEnumerable<ProjectInviteDto>>;

