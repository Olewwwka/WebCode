namespace Shared.Contracts.Events;

public class ChatCreatedEvent : IEvent
{
    public string EventType => EventTypes.ChatCreated;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required string ChatType { get; init; } 
    public Guid? ProjectId { get; init; }
    public required IEnumerable<Guid> ParticipantIds { get; init; }
    public required DateTime CreatedAt { get; init; }
}

public class DirectChatCreatedEvent : IEvent
{
    public string EventType => EventTypes.ChatDirectCreated;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required Guid UserAId { get; init; }
    public required Guid UserBId { get; init; }
    public required DateTime CreatedAt { get; init; }
}

public class ChatMessageSentEvent : IEvent
{
    public string EventType => EventTypes.ChatMessageSent;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required Guid MessageId { get; init; }
    public required Guid SenderId { get; init; }
    public required string Content { get; init; }
    public required DateTime SentAt { get; init; }
}

public class ChatMessageDeliveredEvent : IEvent
{
    public string EventType => EventTypes.ChatMessageDelivered;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required Guid MessageId { get; init; }
    public required Guid UserId { get; init; }
    public required DateTime DeliveredAt { get; init; }
}

public class ChatMessageReadEvent : IEvent
{
    public string EventType => EventTypes.ChatMessageRead;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required Guid MessageId { get; init; }
    public required Guid UserId { get; init; }
    public required DateTime ReadAt { get; init; }
}

public class ChatPresenceChangedEvent : IEvent
{
    public string EventType => EventTypes.ChatPresenceChanged;
    public int SchemaVersion => 1;

    public required Guid UserId { get; init; }
    public required bool IsOnline { get; init; }
    public DateTime? LastSeenAt { get; init; }
    public DateTime ChangedAt { get; init; } = DateTime.UtcNow;
}

public class ChatMemberInvitedEvent : IEvent
{
    public string EventType => EventTypes.ChatMemberInvited;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required Guid InvitedUserId { get; init; }
    public required Guid InvitedByUserId { get; init; }
    public required DateTime InvitedAt { get; init; }
}

public class ChatMemberRemovedEvent : IEvent
{
    public string EventType => EventTypes.ChatMemberRemoved;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required Guid RemovedUserId { get; init; }
    public required Guid RemovedByUserId { get; init; }
    public required DateTime RemovedAt { get; init; }
}

public class ChatMessageMentionedEvent : IEvent
{
    public string EventType => EventTypes.ChatMessageMentioned;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required Guid MessageId { get; init; }
    public required Guid SenderId { get; init; }
    public required IEnumerable<Guid> MentionedUserIds { get; init; }
    public required string Content { get; init; }
    public required DateTime SentAt { get; init; }
}

public class ChatThreadReplyEvent : IEvent
{
    public string EventType => EventTypes.ChatThreadReply;
    public int SchemaVersion => 1;

    public required Guid ChatId { get; init; }
    public required Guid ThreadId { get; init; }
    public required Guid MessageId { get; init; }
    public required Guid SenderId { get; init; }
    public required IEnumerable<Guid> ThreadParticipantIds { get; init; }
    public required string Content { get; init; }
    public required DateTime SentAt { get; init; }
}
