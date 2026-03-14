using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;

namespace ProjectService.Infrastructure.Configurations
{
    public class ProjectInviteConfiguration : IEntityTypeConfiguration<ProjectInvite>
    {
        public void Configure(EntityTypeBuilder<ProjectInvite> builder)
        {
            builder.ToTable("project_invites");

            builder.HasKey(i => i.Id);
            builder.Property(i => i.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            builder.Property(i => i.ProjectId)
                .HasColumnName("project_id")
                .IsRequired();

            builder.Property(i => i.InviterId)
                .HasColumnName("inviter_id")
                .IsRequired();

            builder.Property(i => i.InviteeId)
                .HasColumnName("invitee_id");

            builder.Property(i => i.InviteeEmail)
                .HasColumnName("invitee_email")
                .HasMaxLength(255)
                .IsRequired();

            builder.Property(i => i.Token)
                .HasColumnName("token")
                .HasMaxLength(256)
                .IsRequired();

            builder.Property(i => i.Status)
                .HasColumnName("status")
                .HasConversion<int>()
                .IsRequired();

            builder.Property(i => i.ExpiresAt)
                .HasColumnName("expires_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            builder.Property(i => i.SentAt)
                .HasColumnName("sent_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            builder.HasIndex(i => i.Token)
                .IsUnique()
                .HasDatabaseName("ix_project_invites_token_unique");

            builder.HasIndex(i => new { i.ProjectId, i.InviteeEmail })
                .HasDatabaseName("ix_project_invites_project_id_invitee_email");

            builder.HasIndex(i => i.ProjectId)
                .HasDatabaseName("ix_project_invites_project_id");

            builder.HasIndex(i => i.InviteeEmail)
                .HasDatabaseName("ix_project_invites_invitee_email");

            builder.HasOne(i => i.Project)
                .WithMany(p => p.Invites)
                .HasForeignKey(i => i.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
