using IdentityService.API.SignalR;
using IdentityService.Core.Abstractions.Services;
using Microsoft.AspNetCore.SignalR;

namespace IdentityService.API.Services
{
    public class FriendsNotifier : IFriendsNotifier
    {
        private readonly IHubContext<FriendsHub> _hub;

        public FriendsNotifier(IHubContext<FriendsHub> hub)
        {
            _hub = hub;
        }

        public Task FriendRequestReceived(Guid targetUserId, Guid fromUserId, CancellationToken cancellationToken)
        {
            return _hub.Clients.User(targetUserId.ToString())
                .SendAsync("FriendRequestReceived", new { fromUserId }, cancellationToken);
        }

        public Task FriendRequestAccepted(Guid userA, Guid userB, CancellationToken cancellationToken)
        {
            return Task.WhenAll(
                _hub.Clients.User(userA.ToString()).SendAsync("FriendRequestAccepted", new { userId = userB }, cancellationToken),
                _hub.Clients.User(userB.ToString()).SendAsync("FriendRequestAccepted", new { userId = userA }, cancellationToken)
            );
        }

        public Task FriendRequestDeclined(Guid targetUserId, Guid fromUserId, CancellationToken cancellationToken)
        {
            return _hub.Clients.User(targetUserId.ToString())
                .SendAsync("FriendRequestDeclined", new { userId = fromUserId }, cancellationToken);
        }

        public Task FriendRemoved(Guid userA, Guid userB, CancellationToken cancellationToken)
        {
            return Task.WhenAll(
                _hub.Clients.User(userA.ToString()).SendAsync("FriendRemoved", new { userId = userB }, cancellationToken),
                _hub.Clients.User(userB.ToString()).SendAsync("FriendRemoved", new { userId = userA }, cancellationToken)
            );
        }
    }
}
