using ProjectService.Core.Enums;

namespace ProjectService.Core.Entities
{
    public class Project
    {
        public Guid Id { get; set; }
        public Guid OwnerId { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public ProjectLanguage Language { get; set; }
        public bool IsPublic { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public List<ProjectFile> Files { get; set; } = new();
        public List<ProjectMember> Members { get; set; }  = new();
        public List<ProjectHistory> History { get; set; } = new();
        public List<ProjectInvite> Invites { get; set; } = new();
        public Project()
        {

        }
    }
}
