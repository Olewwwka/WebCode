using Microsoft.EntityFrameworkCore;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;
using ProjectService.Infrastructure;

namespace ProjectService.Infrastructure.Repositories;

public class ProjectHistoryRepository : RepositoryBase<ProjectHistory>, IProjectHistoryRepository
{
    public ProjectHistoryRepository(ProjectServiceDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<ProjectHistory>> GetByProjectIdAsync(Guid projectId, int limit, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(h => h.ProjectId == projectId)
            .OrderByDescending(h => h.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}

