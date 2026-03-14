using IdentityService.Core.Entities;

namespace IdentityService.Core.Abstractions.Repositories
{
    public interface IRolesRepository : IRepositoryBase<RoleEntity>
    {
        Task<RoleEntity> GetRoleByNameAsync(string name, CancellationToken cancellationToken);
        Task<RoleEntity?> GetByNameAsync(string name, CancellationToken cancellationToken);
        Task<List<RoleEntity>> GetAllAsync(CancellationToken cancellationToken);
    }
}
