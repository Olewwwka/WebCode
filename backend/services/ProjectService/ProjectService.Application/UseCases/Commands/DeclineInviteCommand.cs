using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record DeclineInviteCommand(
    Guid InviteId,
    Guid UserId
) : IRequest;


