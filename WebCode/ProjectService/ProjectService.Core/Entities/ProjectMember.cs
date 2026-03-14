using ProjectService.Core.Enums;

namespace ProjectService.Core.Entities
{
    public class ProjectMember
    {
        public Guid Id { get; set; }
        public Guid ProjectId { get; set; }
        public Project Project { get; set; }
        public Guid MemberId { get; set; }

        public ProjectMemberPermissions Permissions { get; set; }
        public DateTime JoinedAt { get; set; }

        public ProjectMember()
        {
            
        }
    }
}
