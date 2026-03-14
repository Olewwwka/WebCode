namespace Shared.Contracts.Events;

public class SubscriptionStartedEvent : IEvent
{
    public string EventType => EventTypes.SubscriptionStarted;
    public int SchemaVersion => 1;

    public required Guid SubscriptionId { get; init; }
    public required Guid UserId { get; init; }
    public required string PlanName { get; init; }
    public required DateTime StartedAt { get; init; }
    public required DateTime ExpiresAt { get; init; }
}

public class SubscriptionEndedEvent : IEvent
{
    public string EventType => EventTypes.SubscriptionEnded;
    public int SchemaVersion => 1;

    public required Guid SubscriptionId { get; init; }
    public required Guid UserId { get; init; }
    public required string PlanName { get; init; }
    public required DateTime EndedAt { get; init; }
    public string? Reason { get; init; }
}

public class PaymentSuccessEvent : IEvent
{
    public string EventType => EventTypes.PaymentSuccess;
    public int SchemaVersion => 1;

    public required Guid PaymentId { get; init; }
    public required Guid SubscriptionId { get; init; }
    public required Guid UserId { get; init; }
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required DateTime PaidAt { get; init; }
}

public class PaymentFailedEvent : IEvent
{
    public string EventType => EventTypes.PaymentFailed;
    public int SchemaVersion => 1;

    public required Guid PaymentId { get; init; }
    public required Guid SubscriptionId { get; init; }
    public required Guid UserId { get; init; }
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required string Reason { get; init; }
    public required DateTime FailedAt { get; init; }
}

