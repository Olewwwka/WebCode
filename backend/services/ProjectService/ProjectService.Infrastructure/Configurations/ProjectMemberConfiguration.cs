using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectService.Core.Entities;

namespace ProjectService.Infrastructure.Configurations
{
    public class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
    {
        public void Configure(EntityTypeBuilder<ProjectMember> builder)
        {
            builder.ToTable("project_members");

            builder.HasKey(m => m.Id);
            builder.Property(m => m.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            builder.Property(m => m.ProjectId)
                .HasColumnName("project_id")
                .IsRequired();

            builder.Property(m => m.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            builder.Property(m => m.Role)
                .HasColumnName("role")
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(m => m.Permissions)
                .HasColumnName("permissions")
                .HasConversion<int>()
                .IsRequired();

            builder.Property(m => m.JoinedAt)
                .HasColumnName("joined_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            builder.HasIndex(m => new { m.ProjectId, m.UserId })
                .IsUnique()
                .HasDatabaseName("ix_project_members_project_id_user_id_unique");

            builder.HasIndex(m => m.ProjectId)
                .HasDatabaseName("ix_project_members_project_id");

            builder.HasIndex(m => m.UserId)
                .HasDatabaseName("ix_project_members_user_id");

            builder.HasOne(m => m.Project)
                .WithMany(p => p.Members)
                .HasForeignKey(m => m.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
