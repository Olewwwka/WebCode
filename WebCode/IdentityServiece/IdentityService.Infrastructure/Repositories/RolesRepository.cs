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
    }
}
