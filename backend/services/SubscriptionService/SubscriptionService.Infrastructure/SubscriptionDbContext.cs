using Microsoft.EntityFrameworkCore;
using SubscriptionService.Core.Entities;

namespace SubscriptionService.Infrastructure;

public class SubscriptionDbContext : DbContext
{
    public SubscriptionDbContext(DbContextOptions<SubscriptionDbContext> options) : base(options)
    {
    }

    public DbSet<Subscription> Subscriptions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.ToTable("subscriptions");
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Tier).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            
            entity.Property(e => e.StripeCustomerId).HasMaxLength(255);
            entity.Property(e => e.StripeSubscriptionId).HasMaxLength(255);
            entity.Property(e => e.StripePriceId).HasMaxLength(255);
            
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.StripeCustomerId);
            entity.HasIndex(e => e.StripeSubscriptionId);
        });
    }
}
