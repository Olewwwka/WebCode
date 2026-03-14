using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;

namespace ProjectService.Infrastructure.Configurations
{
    public class ProjectHistoryConfiguration : IEntityTypeConfiguration<ProjectHistory>
    {
        public void Configure(EntityTypeBuilder<ProjectHistory> builder)
        {
            builder.ToTable("project_history");

            builder.HasKey(h => h.Id);
            builder.Property(h => h.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            builder.Property(h => h.ProjectId)
                .HasColumnName("project_id")
                .IsRequired();

            builder.Property(h => h.ActorId)
                .HasColumnName("actor_id")
                .IsRequired();

            builder.Property(h => h.Action)
                .HasColumnName("action")
                .HasConversion<int>()
                .IsRequired();

            builder.Property(h => h.Details)
                .HasColumnName("details")
                .HasColumnType("jsonb");

            builder.Property(h => h.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            builder.HasIndex(h => new { h.ProjectId, h.CreatedAt })
                .HasDatabaseName("ix_project_history_project_id_created_at");

            builder.HasIndex(h => h.ActorId)
                .HasDatabaseName("ix_project_history_actor_id");

            builder.HasOne(h => h.Project)
                .WithMany(p => p.History)
                .HasForeignKey(h => h.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
