using ProjectService.Core.Enums;

namespace ProjectService.Application.Services;

public static class RolePermissionDefaults
{
    public const string RoleAdmin = "Admin";
    public const string RoleContributor = "Contributor";
    public const string RoleReader = "Reader";

    public static ProjectMemberPermissions GetForRole(string role) =>
        role switch
        {
            RoleAdmin => ProjectMemberPermissions.FullAccess,
            RoleContributor => ProjectMemberPermissions.ViewFiles |
                               ProjectMemberPermissions.EditFiles |
                               ProjectMemberPermissions.CreateFiles |
                               ProjectMemberPermissions.DeleteFiles |
                               ProjectMemberPermissions.Chat,
            RoleReader => ProjectMemberPermissions.ViewFiles |
                          ProjectMemberPermissions.Chat,
            _ => ProjectMemberPermissions.None
        };
}
