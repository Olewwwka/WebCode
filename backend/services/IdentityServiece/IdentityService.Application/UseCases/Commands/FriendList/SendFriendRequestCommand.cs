using MediatR;

namespace IdentityService.Application.UseCases.Commands.FriendList
{
    public record SendFriendRequestCommand(Guid UserId, Guid FriendId) : IRequest<bool>
    {
    }
}
