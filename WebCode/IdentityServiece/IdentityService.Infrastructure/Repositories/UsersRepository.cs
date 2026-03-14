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
    }
}
