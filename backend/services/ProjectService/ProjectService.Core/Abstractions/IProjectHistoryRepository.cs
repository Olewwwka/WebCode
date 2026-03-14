using ProjectService.Core.Entities;

namespace ProjectService.Core.Abstractions;

public interface IProjectHistoryRepository : IRepository<ProjectHistory>
{
    Task<IEnumerable<ProjectHistory>> GetByProjectIdAsync(Guid projectId, int limit, CancellationToken cancellationToken = default);
}

