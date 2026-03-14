using IdentityService.Core.Entities;

namespace IdentityService.Core.Abstractions.Repositories
{
    public interface IUsersRepository : IRepositoryBase<UserEntity>
    {
        Task<List<UserEntity>> SearchUsersAsync(string searchTerm, Guid currentUserId, int limit = 20, CancellationToken cancellationToken = default);
        Task<UserEntity> GetUserByEmailAsync(string email, CancellationToken cancellationToken);
        Task SetOnlineStatus(Guid userId, bool isOnline);
    }
}
