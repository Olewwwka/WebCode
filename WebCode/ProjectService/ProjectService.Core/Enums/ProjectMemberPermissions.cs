namespace ProjectService.Core.Enums
{
    [Flags]
    public enum ProjectMemberPermissions
    {
        None = 0,
        FullAccess = 1 << 0,
        Edit = 1 << 1,
        CreateFile = 1 << 2,
        AddMembers = 1 << 3
    }
}
