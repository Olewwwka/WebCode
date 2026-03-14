using ProjectService.Core.Abstractions;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Core.Enums;
using ProjectService.Core.Exceptions;

namespace ProjectService.Application.Services;

    public class PermissionService : IPermissionService
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IProjectMemberRepository _memberRepository;

    public PermissionService(
        IProjectRepository projectRepository,
        IProjectMemberRepository memberRepository)
    {
        _projectRepository = projectRepository;
        _memberRepository = memberRepository;
    }

    public async Task<bool> IsOwnerAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetByIdAsync(projectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {projectId} not found");
        }

        return project.OwnerId == userId;
    }

    public async Task<ProjectMemberPermissions?> GetUserPermissionsAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var member = await _memberRepository.GetByProjectAndUserIdAsync(projectId, userId, cancellationToken);
        return member?.Permissions;
    }

    public async Task<ProjectMemberPermissions> GetEffectivePermissionsAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (await IsOwnerAsync(projectId, userId, cancellationToken))
        {
            return ProjectMemberPermissions.FullAccess;
        }

        var permissions = await GetUserPermissionsAsync(projectId, userId, cancellationToken);
        return permissions ?? ProjectMemberPermissions.None;
    }

    private static bool HasPermission(ProjectMemberPermissions? permissions, ProjectMemberPermissions required)
    {
        if (permissions == null)
        {
            return false;
        }

        return permissions.Value.HasFlag(ProjectMemberPermissions.FullAccess) ||
               permissions.Value.HasFlag(required);
    }

    public async Task<bool> CanManageProjectAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (await IsOwnerAsync(projectId, userId, cancellationToken))
        {
            return true;
        }

        var permissions = await GetUserPermissionsAsync(projectId, userId, cancellationToken);
        return HasPermission(permissions, ProjectMemberPermissions.ManageProject);
    }

    public async Task<bool> CanManageMembersAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (await IsOwnerAsync(projectId, userId, cancellationToken))
        {
            return true;
        }

        var permissions = await GetUserPermissionsAsync(projectId, userId, cancellationToken);
        return HasPermission(permissions, ProjectMemberPermissions.ManageMembers);
    }

    public async Task<bool> CanEditFilesAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (await IsOwnerAsync(projectId, userId, cancellationToken))
        {
            return true;
        }

        var permissions = await GetUserPermissionsAsync(projectId, userId, cancellationToken);
        return HasPermission(permissions, ProjectMemberPermissions.EditFiles) ||
               HasPermission(permissions, ProjectMemberPermissions.CreateFiles) ||
               HasPermission(permissions, ProjectMemberPermissions.DeleteFiles);
    }

    public async Task<bool> CanViewProjectAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var project = await _projectRepository.GetByIdAsync(projectId, includeDeleted: false, cancellationToken);
        if (project == null)
        {
            throw new ProjectNotFoundException($"Project with id {projectId} not found");
        }

        if (project.IsPublic)
        {
            return true;
        }

        if (project.OwnerId == userId)
        {
            return true;
        }

        var permissions = await GetUserPermissionsAsync(projectId, userId, cancellationToken);
        return HasPermission(permissions, ProjectMemberPermissions.ViewFiles);
    }
}

