using FileService.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Messaging;

namespace FileService.Infrastructure;

public class FileServiceDbContext : DbContext
{
    public DbSet<FileMetadata> FileMetadata { get; set; }
    public DbSet<FileChangeHistory> FileChangeHistory { get; set; }
    public DbSet<ProcessedEvent> ProcessedEvents { get; set; }
    
    public FileServiceDbContext(DbContextOptions<FileServiceDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FileServiceDbContext).Assembly);
    }
}


