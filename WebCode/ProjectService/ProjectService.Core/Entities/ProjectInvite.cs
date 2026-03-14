using ProjectService.Core.Enums;

namespace ProjectService.Core.Entities
{
    public class ProjectInvite
    {
        public Guid Id { get; set; }
        public Guid ProjectId { get; set; }
        public Project Project { get; set; } 
        public Guid InviterId { get; set; }
        public Guid InviteeId { get; set; }
        public ProjectInviteStatus Status { get; set; }
        public DateTime SentAt { get; set; }
        public ProjectInvite()
        {
            
        }
    }
}
