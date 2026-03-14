using ProjectService.Core.Enums;

namespace ProjectService.Application.DTO;

public class ProjectMemberDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = string.Empty;
    public ProjectMemberPermissions Permissions { get; set; }
    public DateTime JoinedAt { get; set; }
}

