using FileService.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileService.Infrastructure.Configurations;

public class FileMetadataConfiguration : IEntityTypeConfiguration<FileMetadata>
{
    public void Configure(EntityTypeBuilder<FileMetadata> builder)
    {
        builder.ToTable("file_metadata");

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

        builder.Property(f => f.MinIOObjectName)
            .HasColumnName("minio_object_name")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(f => f.FileType)
            .HasColumnName("file_type")
            .HasMaxLength(100);

        builder.Property(f => f.FileSize)
            .HasColumnName("file_size")
            .IsRequired();

        builder.Property(f => f.UploadedBy)
            .HasColumnName("uploaded_by")
            .IsRequired();

        builder.Property(f => f.UploadedAt)
            .HasColumnName("uploaded_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(f => f.LastModifiedAt)
            .HasColumnName("last_modified_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(f => f.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(f => f.DeletedAt)
            .HasColumnName("deleted_at")
            .HasColumnType("timestamptz");

        builder.Property(f => f.ParentDirectoryId)
            .HasColumnName("parent_directory_id");

        
        builder.HasIndex(f => f.ProjectId)
            .HasDatabaseName("ix_file_metadata_project_id");

        builder.HasIndex(f => new { f.ProjectId, f.IsDeleted })
            .HasDatabaseName("ix_file_metadata_project_id_is_deleted");

        builder.HasIndex(f => f.MinIOObjectName)
            .HasDatabaseName("ix_file_metadata_minio_object_name");

        builder.HasIndex(f => f.ParentDirectoryId)
            .HasDatabaseName("ix_file_metadata_parent_directory_id");

        
        builder.HasOne(f => f.ParentDirectory)
            .WithMany(p => p.Children)
            .HasForeignKey(f => f.ParentDirectoryId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}


