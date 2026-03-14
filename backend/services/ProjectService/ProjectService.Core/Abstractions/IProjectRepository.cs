using ProjectService.Core.Entities;

namespace ProjectService.Core.Abstractions;

public interface IProjectRepository : IRepository<Project>
{
    Task<Project?> GetByIdAsync(Guid id, bool includeDeleted, CancellationToken cancellationToken = default);
    Task<PagedResult<Project>> GetByOwnerIdAsync(Guid ownerId, PagingOptions paging, CancellationToken cancellationToken = default);
    Task<PagedResult<Project>> GetByMemberIdAsync(Guid memberId, PagingOptions paging, CancellationToken cancellationToken = default);
    Task<PagedResult<Project>> SearchAsync(string searchTerm, PagingOptions paging, CancellationToken cancellationToken = default);
    Task<PagedResult<Project>> GetPublicProjectsAsync(PagingOptions paging, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task RestoreAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<Project>> GetAllAsync(string? search, bool includeDeleted, PagingOptions paging, CancellationToken cancellationToken = default);
}

