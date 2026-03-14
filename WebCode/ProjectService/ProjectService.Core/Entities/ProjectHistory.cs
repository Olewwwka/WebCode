using ProjectService.Core.Enums;

namespace ProjectService.Core.Entities
{
    public class ProjectHistory
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid ProjectId { get; set; }
        public Project Project { get; set; }

        public ProjectActions Action { get; set; }
        public string Details { get; set; }
        public DateTime CreatedAt { get; set; }
        public ProjectHistory()
        {
            
        }
    }
}
