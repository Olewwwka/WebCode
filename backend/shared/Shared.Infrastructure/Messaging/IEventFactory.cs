using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public interface IEventFactory
{
    IEvent? CreateEvent(string eventType, string jsonPayload);
}

