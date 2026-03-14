using FileService.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileService.Infrastructure.Configurations;

public class FileChangeHistoryConfiguration : IEntityTypeConfiguration<FileChangeHistory>
{
    public void Configure(EntityTypeBuilder<FileChangeHistory> builder)
    {
        builder.ToTable("file_change_history");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.FileId)
            .HasColumnName("file_id")
            .IsRequired();

        builder.Property(x => x.ProjectId)
            .HasColumnName("project_id")
            .IsRequired();

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(x => x.UserName)
            .HasColumnName("user_name")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(x => x.Patch)
            .HasColumnName("patch")
            .IsRequired();

        builder.Property(x => x.PreviousContent)
            .HasColumnName("previous_content");

        builder.Property(x => x.StartLine)
            .HasColumnName("start_line")
            .IsRequired();

        builder.Property(x => x.EndLine)
            .HasColumnName("end_line")
            .IsRequired();

        builder.Property(x => x.ChangeType)
            .HasColumnName("change_type")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Timestamp)
            .HasColumnName("timestamp")
            .IsRequired();

        builder.HasIndex(x => x.FileId).HasDatabaseName("ix_file_change_history_file_id");
        builder.HasIndex(x => x.ProjectId).HasDatabaseName("ix_file_change_history_project_id");
        builder.HasIndex(x => new { x.FileId, x.Timestamp }).HasDatabaseName("ix_file_change_history_file_timestamp");

        builder.HasOne(x => x.File)
            .WithMany()
            .HasForeignKey(x => x.FileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
