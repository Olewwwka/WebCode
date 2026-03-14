using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;

namespace ProjectService.Infrastructure.Configurations
{
    public class ProjectConfiguration : IEntityTypeConfiguration<Project>
    {
        public void Configure(EntityTypeBuilder<Project> builder)
        {
            builder.ToTable("projects");

            builder.HasKey(p => p.Id);
            builder.Property(p => p.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            builder.Property(p => p.OwnerId)
                .HasColumnName("owner_id")
                .IsRequired();

            builder.Property(p => p.Name)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(p => p.Description)
                .HasColumnName("description")
                .HasMaxLength(1000);

            builder.Property(p => p.Language)
                .HasColumnName("language")
                .HasConversion<int>()
                .IsRequired();

            builder.Property(p => p.IsPublic)
                .HasColumnName("is_public")
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(p => p.IsDeleted)
                .HasColumnName("is_deleted")
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(p => p.DeletedAt)
                .HasColumnName("deleted_at")
                .HasColumnType("timestamptz");

            builder.Property(p => p.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            builder.Property(p => p.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            builder.HasIndex(p => p.OwnerId)
                .HasDatabaseName("ix_projects_owner_id");

            builder.HasIndex(p => new { p.IsDeleted, p.CreatedAt })
                .HasDatabaseName("ix_projects_is_deleted_created_at");

            builder.HasIndex(p => p.Name)
                .HasDatabaseName("ix_projects_name");

            builder.HasMany(p => p.Members)
                .WithOne(m => m.Project)
                .HasForeignKey(m => m.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.History)
                .WithOne(h => h.Project)
                .HasForeignKey(h => h.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.Invites)
                .WithOne(i => i.Project)
                .HasForeignKey(i => i.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.Files)
                .WithOne(f => f.Project)
                .HasForeignKey(f => f.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
