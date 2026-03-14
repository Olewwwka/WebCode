using ChatService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatService.DAL.Persistence;

public class ChatDbContext : DbContext
{
    public ChatDbContext(DbContextOptions<ChatDbContext> options) : base(options)
    {
    }

    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Type).IsRequired();
            entity.HasMany(c => c.Participants)
                  .WithOne(p => p.Conversation!)
                  .HasForeignKey(p => p.ConversationId);
            entity.HasMany(c => c.Messages)
                  .WithOne(m => m.Conversation!)
                  .HasForeignKey(m => m.ConversationId);
            entity.HasIndex(c => c.ProjectId);
        });

        modelBuilder.Entity<Participant>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => new { p.ConversationId, p.UserId }).IsUnique();
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.HasIndex(m => new { m.ConversationId, m.CreatedAt });
        });

        modelBuilder.Entity<ProcessedEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.EventId, e.ConsumerService }).IsUnique();
        });
    }
}
