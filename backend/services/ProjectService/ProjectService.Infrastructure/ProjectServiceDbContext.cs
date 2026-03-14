using Microsoft.EntityFrameworkCore;
using ProjectService.Core.Entities;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Infrastructure
{
    public class ProjectServiceDbContext : DbContext
    {
        public DbSet<Project> Projects { get; set; }
        public DbSet<ProjectFile> ProjectFiles { get; set; }
        public DbSet<ProjectHistory> ProjectHistories { get; set; }
        public DbSet<ProjectInvite> ProjectInvites { get; set; }
        public DbSet<ProjectMember> ProjectMembers { get; set; }
        public DbSet<ProcessedEvent> ProcessedEvents { get; set; }
        public ProjectServiceDbContext(DbContextOptions<ProjectServiceDbContext> options) : base(options)
        {
            
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProjectServiceDbContext).Assembly);
        }
    }
}
