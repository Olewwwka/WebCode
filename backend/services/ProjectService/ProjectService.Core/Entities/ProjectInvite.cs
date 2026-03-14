using ProjectService.Core.Enums;

namespace ProjectService.Core.Entities
{
    public class ProjectInvite
    {
        public Guid Id { get; set; }
        public Guid ProjectId { get; set; }
        public Project Project { get; set; } 
        public Guid InviterId { get; set; }
        public Guid? InviteeId { get; set; }
        public ProjectInviteStatus Status { get; set; }
        public string InviteeEmail { get; set; }
        public string Token { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime SentAt { get; set; }
        public ProjectInvite()
        {

        }
    }
}
