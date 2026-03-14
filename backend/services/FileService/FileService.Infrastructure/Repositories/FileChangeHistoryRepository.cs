using FileService.Core.Abstractions;
using FileService.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace FileService.Infrastructure.Repositories;

public class FileChangeHistoryRepository : IFileChangeHistoryRepository
{
    private readonly FileServiceDbContext _context;

    public FileChangeHistoryRepository(FileServiceDbContext context)
    {
        _context = context;
    }

    public async Task<FileChangeHistory> AddAsync(FileChangeHistory history, CancellationToken cancellationToken = default)
    {
        await _context.FileChangeHistory.AddAsync(history, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return history;
    }

    public async Task<IEnumerable<FileChangeHistory>> GetByFileIdAsync(Guid fileId, int take = 50, CancellationToken cancellationToken = default)
    {
        return await _context.FileChangeHistory
            .Where(h => h.FileId == fileId)
            .OrderByDescending(h => h.Timestamp)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<FileChangeHistory>> GetByProjectIdAsync(Guid projectId, int take = 100, CancellationToken cancellationToken = default)
    {
        return await _context.FileChangeHistory
            .Where(h => h.ProjectId == projectId)
            .OrderByDescending(h => h.Timestamp)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}


