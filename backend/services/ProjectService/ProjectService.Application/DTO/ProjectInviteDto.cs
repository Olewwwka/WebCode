using ProjectService.Core.Enums;

namespace ProjectService.Application.DTO;

public class ProjectInviteDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid InviterId { get; set; }
    public Guid? InviteeId { get; set; }
    public string InviteeEmail { get; set; } = string.Empty;
    public ProjectInviteStatus Status { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

