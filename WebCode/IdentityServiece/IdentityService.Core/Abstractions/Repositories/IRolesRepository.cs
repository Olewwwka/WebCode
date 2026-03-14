using IdentityService.Core.Entities;

namespace IdentityService.Core.Abstractions.Repositories
{
    public interface IRolesRepository : IRepositoryBase<RoleEntity>
    {
        Task<RoleEntity> GetRoleByNameAsync(string name, CancellationToken cancellationToken);
    }
}
