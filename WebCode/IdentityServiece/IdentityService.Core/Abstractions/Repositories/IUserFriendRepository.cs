using IdentityService.Core.Entities;
using IdentityService.Core.Enums;

namespace IdentityService.Core.Abstractions.Repositories
{
    public interface IUserFriendRepository
    {
        Task SendFriendRequest(UserFriend userFriend, CancellationToken cancellationToken);
        Task ChangeFriendStatus(UserFriend userFriend, FriendStatus status, CancellationToken cancellationToken);
        Task RemoveFriend(Guid userId, Guid friendId, CancellationToken cancellationToken);

        Task<UserFriend> GetRelationAsync(Guid userId, Guid friendId, CancellationToken cancellationToken);

        Task<List<UserFriend>> GetFriends(Guid userId, CancellationToken cancellationToken);
        Task<List<UserFriend>> GetIncomingRequests(Guid userId, CancellationToken cancellationToken);
        Task<List<UserFriend>> GetOutgoingRequests(Guid userId, CancellationToken cancellationToken);

    }
}
