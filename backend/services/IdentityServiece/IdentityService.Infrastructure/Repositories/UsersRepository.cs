using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories
{
    public class UsersRepository : RepositoryBase<UserEntity>, IUsersRepository
    {
        public UsersRepository(IdentityServiceDbContext dbContext) : base(dbContext)
        {
        }

        public new async Task<UserEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _dbContext.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        public async Task<UserEntity> GetUserByEmailAsync(string email, CancellationToken cancellationToken)
        {
            var user = await _dbContext.Users
                .Include(x => x.Role)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

            return user;
        }

        public async Task<List<UserEntity>> SearchUsersAsync(string searchTerm, Guid currentUserId, int limit = 20, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return new List<UserEntity>();
            }

            var searchLower = searchTerm.ToLower().Trim();

            var users = await _dbContext.Users
                .Include(x => x.Role)
                .AsNoTracking()
                .Where(x =>
                    x.Id != currentUserId && 
                    (x.Name.ToLower().Contains(searchLower) ||
                     x.Email.ToLower().Contains(searchLower)))
                .OrderBy(x => x.Name) 
                .Take(limit)
                .ToListAsync(cancellationToken);

            return users;
        }

        public async Task SetOnlineStatus(Guid userId, bool isOnline)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user != null)
            {
                user.IsOnline = isOnline;
                if (isOnline is false)
                    user.LastOnline = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync();
            }
        }

        public async Task<(List<UserEntity> Users, int TotalCount)> GetAllUsersAsync(int page, int pageSize, CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Users
                .Include(x => x.Role)
                .AsNoTracking();

            var totalCount = await query.CountAsync(cancellationToken);

            var users = await query
                .OrderBy(x => x.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (users, totalCount);
        }

        public async Task SetBanStatusAsync(Guid userId, bool isBanned, string? reason, CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users.FindAsync(new object[] { userId }, cancellationToken);
            if (user != null)
            {
                user.IsBanned = isBanned;
                user.BanReason = isBanned ? reason : null;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        public async Task SetUserRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users.FindAsync(new object[] { userId }, cancellationToken);
            if (user != null)
            {
                user.RoleId = roleId;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
