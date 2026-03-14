using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Entities;
using IdentityService.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories
{
    public class UserFriendRepository : IUserFriendRepository
    {
        private readonly IdentityServiceDbContext _dbContext;

        public UserFriendRepository(IdentityServiceDbContext context)
        {
            _dbContext = context;
        }

        public async Task<UserFriend> GetRelationAsync(Guid userId, Guid friendId, CancellationToken cancellationToken)
        {
            var relation = await _dbContext.Friends
                .Where(f =>
                    (f.UserId == userId && f.FriendId == friendId) ||
                    (f.UserId == friendId && f.FriendId == userId))
                .FirstOrDefaultAsync(cancellationToken);

            return relation;
        }

        public async Task ChangeFriendStatus(UserFriend userFriend, FriendStatus status, CancellationToken cancellationToken)
        {
            await _dbContext.Friends
                .Where(f => f.UserId == userFriend.UserId && f.FriendId == userFriend.FriendId)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(f => f.FriendStatus, status),
                    cancellationToken
                );
        }

        public async Task<List<UserFriend>> GetFriends(Guid userId, CancellationToken cancellationToken)
        {
            var friendList = await _dbContext.Friends
                .Where(f =>
                    (f.UserId == userId || f.FriendId == userId) &&
                    f.FriendStatus == FriendStatus.Friend)
                .Include(f => f.User)
                .Include(f => f.Friend)
                .ToListAsync(cancellationToken);

            return friendList;
        }

        public async Task<List<UserFriend>> GetIncomingRequests(Guid userId, CancellationToken cancellationToken)
        {
            return await _dbContext.Friends
                .Where(f => f.FriendId == userId && f.FriendStatus == FriendStatus.Pending)
                .Include(f => f.User)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<UserFriend>> GetOutgoingRequests(Guid userId, CancellationToken cancellationToken)
        {
            return await _dbContext.Friends
                .Where(f => f.UserId == userId && f.FriendStatus == FriendStatus.Pending)
                .Include(f => f.Friend)
                .ToListAsync(cancellationToken);
        }

        public async Task SendFriendRequest(UserFriend userFriend, CancellationToken cancellationToken)
        {
            await _dbContext.Friends.AddAsync(userFriend, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task RemoveFriend(Guid userId, Guid friendId, CancellationToken cancellationToken)
        {
            await _dbContext.Friends
                .Where(f =>
                    (f.UserId == userId && f.FriendId == friendId) ||
                    (f.UserId == friendId && f.FriendId == userId))
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
