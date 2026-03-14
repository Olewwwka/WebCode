using FileService.Core.Abstractions;
using FileService.Core.Entities;
using FileService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FileService.Infrastructure.Repositories;

public class FileMetadataRepository : RepositoryBase<FileMetadata>, IFileMetadataRepository
{
    public FileMetadataRepository(FileServiceDbContext context) : base(context)
    {
    }

    public new async Task<FileMetadata?> GetByIdAsync(Guid id, bool includeDeleted, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        if (!includeDeleted)
        {
            query = query.Where(f => !f.IsDeleted);
        }

        return await query.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
    }

    public async Task<FileMetadata?> GetByMinIOObjectNameAsync(string minioObjectName, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(f => f.MinIOObjectName == minioObjectName && !f.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<FileMetadata?> GetByProjectAndPathAsync(Guid projectId, string filePath, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(f => f.ProjectId == projectId && f.FilePath == filePath && !f.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<FileMetadata>> GetByProjectIdAsync(
        Guid projectId,
        string? path = null,
        bool includeDeleted = false,
        PagingOptions paging = default,
        CancellationToken cancellationToken = default)
    {
        if (paging == null)
        {
            paging = new PagingOptions();
        }

        var query = _dbSet.AsQueryable();

        query = query.Where(f => f.ProjectId == projectId);

        if (!string.IsNullOrEmpty(path))
        {
            query = query.Where(f => f.FilePath.StartsWith(path));
        }

        if (!includeDeleted)
        {
            query = query.Where(f => !f.IsDeleted);
        }

        query = query.OrderBy(f => f.FilePath);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(paging.Skip)
            .Take(paging.Take)
            .ToListAsync(cancellationToken);

        return new PagedResult<FileMetadata>
        {
            Items = items,
            TotalCount = totalCount,
            Page = paging.Page,
            PageSize = paging.PageSize
        };
    }

    public async Task<IEnumerable<FileMetadata>> GetAllByProjectIdAsync(
        Guid projectId,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        query = query.Where(f => f.ProjectId == projectId);

        if (!includeDeleted)
        {
            query = query.Where(f => !f.IsDeleted);
        }

        return await query.OrderBy(f => f.FilePath).ToListAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var file = await GetByIdAsync(id, includeDeleted: true, cancellationToken);
        if (file != null)
        {
            file.IsDeleted = true;
            file.DeletedAt = DateTime.UtcNow;
            await UpdateAsync(file, cancellationToken);
        }
    }

    public async Task<bool> ExistsByProjectAndPathAsync(Guid projectId, string filePath, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AnyAsync(f => f.ProjectId == projectId && f.FilePath == filePath && !f.IsDeleted, cancellationToken);
    }
}


