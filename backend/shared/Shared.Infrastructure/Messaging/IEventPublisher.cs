using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(IEvent @event, string exchange, string routingKey, CancellationToken cancellationToken = default);
    Task PublishAsync(IEvent @event, CancellationToken cancellationToken = default);
}

