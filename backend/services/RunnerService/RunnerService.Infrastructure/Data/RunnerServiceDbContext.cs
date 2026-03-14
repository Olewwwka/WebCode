using Microsoft.EntityFrameworkCore;
using RunnerService.Core.Entities;

namespace RunnerService.Infrastructure.Data;

public class RunnerServiceDbContext : DbContext
{
    public RunnerServiceDbContext(DbContextOptions<RunnerServiceDbContext> options)
        : base(options)
    {
    }

    public DbSet<ExecutionJob> ExecutionJobs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ExecutionJob>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired(false); 
            entity.Property(e => e.Language).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();

            entity.HasIndex(e => e.ProjectId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.PodName);
        });
    }
}

