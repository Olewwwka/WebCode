using MediatR;

namespace IdentityService.Application.UseCases.Commands.FriendList
{
    public record RemoveFriendCommand(Guid UserId, Guid FriendId) : IRequest<bool>
    {
    }
}
