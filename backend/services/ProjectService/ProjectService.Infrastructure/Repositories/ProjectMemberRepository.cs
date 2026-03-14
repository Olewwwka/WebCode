using Microsoft.EntityFrameworkCore;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;
using ProjectService.Infrastructure;

namespace ProjectService.Infrastructure.Repositories;

public class ProjectMemberRepository : RepositoryBase<ProjectMember>, IProjectMemberRepository
{
    public ProjectMemberRepository(ProjectServiceDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<ProjectMember>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(m => m.ProjectId == projectId)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProjectMember?> GetByProjectAndUserIdAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsTracking()
            .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId, cancellationToken);
    }

    public async Task<bool> IsMemberAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AnyAsync(m => m.ProjectId == projectId && m.UserId == userId, cancellationToken);
    }

    public async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var member = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        if (member != null)
        {
            _dbSet.Remove(member);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}

