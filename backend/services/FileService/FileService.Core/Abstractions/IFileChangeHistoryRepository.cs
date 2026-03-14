using FileService.Core.Entities;

namespace FileService.Core.Abstractions;

public interface IFileChangeHistoryRepository
{
    Task<FileChangeHistory> AddAsync(FileChangeHistory history, CancellationToken cancellationToken = default);
    Task<IEnumerable<FileChangeHistory>> GetByFileIdAsync(Guid fileId, int take = 50, CancellationToken cancellationToken = default);
    Task<IEnumerable<FileChangeHistory>> GetByProjectIdAsync(Guid projectId, int take = 100, CancellationToken cancellationToken = default);
}


