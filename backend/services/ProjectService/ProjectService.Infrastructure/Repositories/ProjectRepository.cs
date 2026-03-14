using Microsoft.EntityFrameworkCore;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;
using ProjectService.Infrastructure;

namespace ProjectService.Infrastructure.Repositories;

public class ProjectRepository : RepositoryBase<Project>, IProjectRepository
{
    public ProjectRepository(ProjectServiceDbContext context) : base(context)
    {
    }

    public new async Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await GetByIdAsync(id, includeDeleted: false, cancellationToken);
    }

    public async Task<Project?> GetByIdAsync(Guid id, bool includeDeleted, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        if (!includeDeleted)
        {
            query = query.Where(p => !p.IsDeleted);
        }

        return await query
            .Include(p => p.Members)
            .Include(p => p.Files)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<PagedResult<Project>> GetByOwnerIdAsync(Guid ownerId, PagingOptions paging, CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Where(p => p.OwnerId == ownerId && !p.IsDeleted)
            .OrderByDescending(p => p.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(paging.Skip)
            .Take(paging.Take)
            .ToListAsync(cancellationToken);

        return new PagedResult<Project>
        {
            Items = items,
            TotalCount = totalCount,
            Page = paging.Page,
            PageSize = paging.PageSize
        };
    }

    public async Task<PagedResult<Project>> GetByMemberIdAsync(Guid memberId, PagingOptions paging, CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Where(p => p.Members.Any(m => m.UserId == memberId) && !p.IsDeleted)
            .OrderByDescending(p => p.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(paging.Skip)
            .Take(paging.Take)
            .ToListAsync(cancellationToken);

        return new PagedResult<Project>
        {
            Items = items,
            TotalCount = totalCount,
            Page = paging.Page,
            PageSize = paging.PageSize
        };
    }

    public async Task<PagedResult<Project>> SearchAsync(string searchTerm, PagingOptions paging, CancellationToken cancellationToken = default)
    {


        var query = _dbSet
            .Where(p => !p.IsDeleted && 
                p.IsPublic && 
                (p.Name.Contains(searchTerm) || (p.Description != null && p.Description.Contains(searchTerm))))
            .OrderByDescending(p => p.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(paging.Skip)
            .Take(paging.Take)
            .ToListAsync(cancellationToken);

        return new PagedResult<Project>
        {
            Items = items,
            TotalCount = totalCount,
            Page = paging.Page,
            PageSize = paging.PageSize
        };
    }

    public async Task<PagedResult<Project>> GetPublicProjectsAsync(PagingOptions paging, CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Where(p => !p.IsDeleted && p.IsPublic)
            .OrderByDescending(p => p.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(paging.Skip)
            .Take(paging.Take)
            .ToListAsync(cancellationToken);

        return new PagedResult<Project>
        {
            Items = items,
            TotalCount = totalCount,
            Page = paging.Page,
            PageSize = paging.PageSize
        };
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        if (project != null)
        {
            project.IsDeleted = true;
            project.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task RestoreAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        if (project != null)
        {
            project.IsDeleted = false;
            project.DeletedAt = null;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<PagedResult<Project>> GetAllAsync(string? search, bool includeDeleted, PagingOptions paging, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        if (!includeDeleted)
        {
            query = query.Where(p => !p.IsDeleted);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Name.Contains(search) || (p.Description != null && p.Description.Contains(search)));
        }

        query = query.OrderByDescending(p => p.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(paging.Skip)
            .Take(paging.Take)
            .ToListAsync(cancellationToken);

        return new PagedResult<Project>
        {
            Items = items,
            TotalCount = totalCount,
            Page = paging.Page,
            PageSize = paging.PageSize
        };
    }
}

