using ProjectService.Core.Enums;

namespace ProjectService.Application.DTO;

public class ProjectPermissionsDto
{
    public Guid ProjectId { get; set; }
    public bool IsOwner { get; set; }
    public ProjectMemberPermissions Permissions { get; set; }
}


