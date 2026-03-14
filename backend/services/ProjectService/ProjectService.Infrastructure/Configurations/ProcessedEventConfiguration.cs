using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectService.Core.Entities;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Infrastructure.Configurations;

public class ProcessedEventConfiguration : IEntityTypeConfiguration<ProcessedEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedEvent> builder)
    {
        builder.ToTable("processed_events");

        builder.HasKey(e => new { e.EventId, e.ConsumerService });

        builder.Property(e => e.EventId)
            .HasColumnName("event_id")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.HandledAt)
            .HasColumnName("handled_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(e => e.ConsumerService)
            .HasColumnName("consumer_service")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(e => new { e.ConsumerService, e.HandledAt })
            .HasDatabaseName("ix_processed_events_consumer_handled_at");

        builder.HasIndex(e => e.HandledAt)
            .HasDatabaseName("ix_processed_events_handled_at");
    }
}

