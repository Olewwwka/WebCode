using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Messaging;

namespace ProjectService.Infrastructure.Repositories;

public class ProcessedEventsRepository : IProcessedEventsRepository
{
    private readonly ProjectServiceDbContext _context;

    public ProcessedEventsRepository(ProjectServiceDbContext context)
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
            var processedEvent = new ProcessedEvent
            {
                EventId = eventId,
                ConsumerService = consumerService,
                HandledAt = DateTime.UtcNow
            };

            await _context.ProcessedEvents.AddAsync(processedEvent, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}

