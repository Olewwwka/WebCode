namespace Shared.Contracts.Events;

public class EventEnvelope
{
    public required string EventId { get; init; }
    public required DateTime Timestamp { get; init; }
    public required string Producer { get; init; }
    public required string Type { get; init; }
    public required int SchemaVersion { get; init; }
    public required object Payload { get; init; }
}

