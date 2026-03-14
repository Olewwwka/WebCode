using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectService.Core.Entities;

namespace ProjectService.Infrastructure.Configurations
{
    public class ProjectFileConfiguration : IEntityTypeConfiguration<ProjectFile>
    {
        public void Configure(EntityTypeBuilder<ProjectFile> builder)
        {
            builder.ToTable("project_files_meta");

            builder.HasKey(f => f.Id);
            builder.Property(f => f.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            builder.Property(f => f.ProjectId)
                .HasColumnName("project_id")
                .IsRequired();

            builder.Property(f => f.FileName)
                .HasColumnName("file_name")
                .HasMaxLength(500)
                .IsRequired();

            builder.Property(f => f.FilePath)
                .HasColumnName("file_path")
                .HasMaxLength(1000)
                .IsRequired();

            builder.Property(f => f.FileType)
                .HasColumnName("file_type")
                .HasMaxLength(100);

            builder.Property(f => f.FileSize)
                .HasColumnName("file_size")
                .IsRequired();

            builder.Property(f => f.IsDeleted)
                .HasColumnName("is_deleted")
                .HasDefaultValue(false)
                .IsRequired();

            builder.Property(f => f.UploadedAt)
                .HasColumnName("uploaded_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            builder.Property(f => f.LastModifiedAt)
                .HasColumnName("last_modified_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            builder.HasIndex(f => f.ProjectId)
                .HasDatabaseName("ix_project_files_meta_project_id");

            builder.HasIndex(f => new { f.ProjectId, f.IsDeleted })
                .HasDatabaseName("ix_project_files_meta_project_id_is_deleted");

            builder.HasOne(f => f.Project)
                .WithMany(p => p.Files)
                .HasForeignKey(f => f.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
