using FileService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Messaging;

namespace FileService.Infrastructure.Repositories;

public class ProcessedEventsRepository : IProcessedEventsRepository
{
    private readonly IServiceScopeFactory _scopeFactory;
    private const string ServiceName = "FileService";

    public ProcessedEventsRepository(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<bool> IsProcessedAsync(string eventId, string consumerService, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FileServiceDbContext>();

        return await context.ProcessedEvents
            .AnyAsync(e => e.EventId == eventId && e.ConsumerService == consumerService, cancellationToken);
    }

    public async Task MarkAsProcessedAsync(string eventId, string consumerService, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FileServiceDbContext>();

        var exists = await context.ProcessedEvents
            .AnyAsync(e => e.EventId == eventId && e.ConsumerService == consumerService, cancellationToken);

        if (!exists)
        {
            var processedEvent = new ProcessedEvent
            {
                EventId = eventId,
                ConsumerService = consumerService,
                HandledAt = DateTime.UtcNow
            };

            await context.ProcessedEvents.AddAsync(processedEvent, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}

