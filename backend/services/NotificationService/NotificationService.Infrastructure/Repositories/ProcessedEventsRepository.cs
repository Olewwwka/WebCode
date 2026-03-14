using Microsoft.EntityFrameworkCore;
using NotificationService.Core.Entities;
using NotificationService.Infrastructure;
using Shared.Infrastructure.Messaging;

namespace NotificationService.Infrastructure.Repositories;

public class ProcessedEventsRepository : IProcessedEventsRepository
{
    private readonly NotificationServiceDbContext _context;

    public ProcessedEventsRepository(NotificationServiceDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsProcessedAsync(string eventId, string consumerService, CancellationToken cancellationToken = default)
    {
        return await _context.ProcessedEvents
            .AnyAsync(e => e.EventId == eventId && e.ConsumerService == consumerService, cancellationToken);
    }

    public async Task MarkAsProcessedAsync(string eventId, string consumerService, CancellationToken cancellationToken = default)
    {
        var exists = await IsProcessedAsync(eventId, consumerService, cancellationToken);
        if (!exists)
        {
            var processedEvent = new Core.Entities.ProcessedEvent
            {
                Id = Guid.NewGuid(),
                EventId = eventId,
                ConsumerService = consumerService,
                ProcessedAt = DateTime.UtcNow
            };

            await _context.ProcessedEvents.AddAsync(processedEvent, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
