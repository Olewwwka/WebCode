namespace IdentityService.Core.Abstractions.Services
{
    public interface IFriendsNotifier
    {
        Task FriendRequestReceived(Guid targetUserId, Guid fromUserId, CancellationToken cancellationToken);
        Task FriendRequestAccepted(Guid userA, Guid userB, CancellationToken cancellationToken);
        Task FriendRequestDeclined(Guid targetUserId, Guid fromUserId, CancellationToken cancellationToken);
        Task FriendRemoved(Guid userA, Guid userB, CancellationToken cancellationToken);
    }
}
