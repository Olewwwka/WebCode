namespace FileService.Application.Services;

public interface IProjectPermissionService
{
    Task<bool> CanViewFilesAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    
    Task<bool> CanEditFilesAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    
    Task<bool> CanManageProjectAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
}


