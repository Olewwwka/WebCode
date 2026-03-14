using ProjectService.Core.Enums;

namespace ProjectService.Core.Abstractions.Services;

public interface IPermissionService
{
    Task<bool> CanManageProjectAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> CanManageMembersAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> CanEditFilesAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> CanViewProjectAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    Task<ProjectMemberPermissions?> GetUserPermissionsAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsOwnerAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
    Task<ProjectMemberPermissions> GetEffectivePermissionsAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
}

