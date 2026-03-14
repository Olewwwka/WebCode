using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public class EventConsumerRegistry : IEventConsumerRegistry
{
    private readonly Dictionary<string, Func<EventEnvelope, CancellationToken, Task>> _handlers = new();

    public void RegisterHandler<T>(string eventType, Func<EventEnvelope, CancellationToken, Task> handler) where T : IEvent
    {
        _handlers[eventType] = handler;
    }

    public Func<EventEnvelope, CancellationToken, Task>? GetHandler(string eventType)
    {
        return _handlers.TryGetValue(eventType, out var handler) ? handler : null;
    }
}

