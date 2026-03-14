namespace ProjectService.Core.Enums
{
    [Flags]
    public enum ProjectMemberPermissions
    {
        None = 0,
        FullAccess = 1 << 0,
        ViewFiles = 1 << 1,
        EditFiles = 1 << 2,
        CreateFiles = 1 << 3,
        DeleteFiles = 1 << 4,
        Chat = 1 << 5,
        ManageMembers = 1 << 6,
        ManageProject = 1 << 7
    }
}
