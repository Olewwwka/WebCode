using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories
{
    public class RolesRepository : RepositoryBase<RoleEntity>, IRolesRepository
    {
        public RolesRepository(IdentityServiceDbContext context) : base(context)
        {
            
        }

        public async Task<RoleEntity> GetRoleByNameAsync(string name, CancellationToken cancellationToken)
        {
            var role = await _dbContext.Roles.SingleOrDefaultAsync(r => r.Name == name, cancellationToken);

            return role;
        }

        public async Task<RoleEntity?> GetByNameAsync(string name, CancellationToken cancellationToken)
        {
            return await _dbContext.Roles.FirstOrDefaultAsync(r => r.Name == name, cancellationToken);
        }

        public async Task<List<RoleEntity>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.Roles.ToListAsync(cancellationToken);
        }
    }
}
