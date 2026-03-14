using FileService.Core.Entities;

namespace FileService.Core.Abstractions;

public interface IFileMetadataRepository : IRepository<FileMetadata>
{
    Task<FileMetadata?> GetByIdAsync(Guid id, bool includeDeleted, CancellationToken cancellationToken = default);
    Task<FileMetadata?> GetByMinIOObjectNameAsync(string minioObjectName, CancellationToken cancellationToken = default);
    Task<FileMetadata?> GetByProjectAndPathAsync(Guid projectId, string filePath, CancellationToken cancellationToken = default);
    Task<PagedResult<FileMetadata>> GetByProjectIdAsync(
        Guid projectId, 
        string? path = null, 
        bool includeDeleted = false, 
        PagingOptions paging = default, 
        CancellationToken cancellationToken = default);
    Task<IEnumerable<FileMetadata>> GetAllByProjectIdAsync(Guid projectId, bool includeDeleted = false, CancellationToken cancellationToken = default);
    Task SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByProjectAndPathAsync(Guid projectId, string filePath, CancellationToken cancellationToken = default);
}


