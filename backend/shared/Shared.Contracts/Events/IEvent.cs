namespace Shared.Contracts.Events;

public interface IEvent
{
    string EventType { get; }
    int SchemaVersion { get; }
}

