using MediatR;

namespace IdentityService.Application.UseCases.Commands.FriendList
{
    public record DeclineFriendRequestCommand(Guid UserId, Guid FriendId) : IRequest<bool>
    {
    }
}
