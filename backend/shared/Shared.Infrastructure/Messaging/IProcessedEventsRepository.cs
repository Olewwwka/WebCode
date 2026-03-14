namespace Shared.Infrastructure.Messaging;

public interface IProcessedEventsRepository
{
    Task<bool> IsProcessedAsync(string eventId, string consumerService, CancellationToken cancellationToken = default);

    Task MarkAsProcessedAsync(string eventId, string consumerService, CancellationToken cancellationToken = default);
}

public class ProcessedEvent
{
    public required string EventId { get; init; }
    public required DateTime HandledAt { get; init; }
    public required string ConsumerService { get; init; }
}

