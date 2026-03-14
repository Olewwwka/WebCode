using MediatR;
using ProjectService.Application.DTO;

namespace ProjectService.Application.UseCases.Commands;

public record AcceptInviteCommand(
    string Token,
    Guid UserId
) : IRequest<ProjectMemberDto>;

