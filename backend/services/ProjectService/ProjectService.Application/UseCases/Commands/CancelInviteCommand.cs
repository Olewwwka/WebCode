using MediatR;

namespace ProjectService.Application.UseCases.Commands;

public record CancelInviteCommand(
    Guid InviteId,
    Guid UserId
) : IRequest;


