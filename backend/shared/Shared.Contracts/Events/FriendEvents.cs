namespace Shared.Contracts.Events;

public class FriendRequestSentEvent : IEvent
{
    public string EventType => EventTypes.FriendRequestSent;
    public int SchemaVersion => 1;

    public required Guid RequestId { get; init; }
    public required Guid FromUserId { get; init; }
    public required Guid ToUserId { get; init; }
    public required string FromUserName { get; init; }
    public required DateTime SentAt { get; init; }
}

public class FriendRequestAcceptedEvent : IEvent
{
    public string EventType => EventTypes.FriendRequestAccepted;
    public int SchemaVersion => 1;

    public required Guid RequestId { get; init; }
    public required Guid UserAId { get; init; }
    public required Guid UserBId { get; init; }
    public required string UserAName { get; init; }
    public required string UserBName { get; init; }
    public required DateTime AcceptedAt { get; init; }
}

public class FriendRequestDeclinedEvent : IEvent
{
    public string EventType => EventTypes.FriendRequestDeclined;
    public int SchemaVersion => 1;

    public required Guid RequestId { get; init; }
    public required Guid FromUserId { get; init; }
    public required Guid ToUserId { get; init; }
    public required string FromUserName { get; init; }
    public required DateTime DeclinedAt { get; init; }
}

public class FriendRemovedEvent : IEvent
{
    public string EventType => EventTypes.FriendRemoved;
    public int SchemaVersion => 1;

    public required Guid UserAId { get; init; }
    public required Guid UserBId { get; init; }
    public required Guid RemovedBy { get; init; }
    public required DateTime RemovedAt { get; init; }
}
