using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public interface IEventConsumer
{
    Task HandleAsync(EventEnvelope envelope, CancellationToken cancellationToken = default);
}

public interface IEventConsumerRegistry
{
    void RegisterHandler<T>(string eventType, Func<EventEnvelope, CancellationToken, Task> handler) where T : IEvent;
    Func<EventEnvelope, CancellationToken, Task>? GetHandler(string eventType);
}

