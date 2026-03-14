namespace Shared.Contracts.Events;

public class ProjectCreatedEvent : IEvent
{
    public string EventType => EventTypes.ProjectCreated;
    public int SchemaVersion => 1;

    public required Guid ProjectId { get; init; }
    public required Guid OwnerId { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required string Language { get; init; }
    public required bool IsPublic { get; init; }
    public required DateTime CreatedAt { get; init; }
}

public class ProjectUpdatedEvent : IEvent
{
    public string EventType => EventTypes.ProjectUpdated;
    public int SchemaVersion => 1;

    public required Guid ProjectId { get; init; }
    public required Guid UpdatedBy { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
    public bool? IsPublic { get; init; }
    public required DateTime UpdatedAt { get; init; }
}

public class ProjectDeletedEvent : IEvent
{
    public string EventType => EventTypes.ProjectDeleted;
    public int SchemaVersion => 1;

    public required Guid ProjectId { get; init; }
    public required Guid DeletedBy { get; init; }
    public required DateTime DeletedAt { get; init; }
}

public class ProjectMemberAddedEvent : IEvent
{
    public string EventType => EventTypes.ProjectMemberAdded;
    public int SchemaVersion => 1;

    public required Guid ProjectId { get; init; }
    public required Guid UserId { get; init; }
    public required string Role { get; init; }
    public required Guid AddedBy { get; init; }
    public required DateTime AddedAt { get; init; }
}

public class ProjectMemberRemovedEvent : IEvent
{
    public string EventType => EventTypes.ProjectMemberRemoved;
    public int SchemaVersion => 1;

    public required Guid ProjectId { get; init; }
    public required Guid UserId { get; init; }
    public required Guid RemovedBy { get; init; }
    public required DateTime RemovedAt { get; init; }
}

public class ProjectMemberRoleChangedEvent : IEvent
{
    public string EventType => EventTypes.ProjectMemberRoleChanged;
    public int SchemaVersion => 1;

    public required Guid ProjectId { get; init; }
    public required Guid UserId { get; init; }
    public required string OldRole { get; init; }
    public required string NewRole { get; init; }
    public required Guid UpdatedBy { get; init; }
    public required DateTime UpdatedAt { get; init; }
}

public class ProjectBroadcastNotificationEvent : IEvent
{
    public string EventType => EventTypes.ProjectBroadcastNotification;
    public int SchemaVersion => 1;

    public required Guid ProjectId { get; init; }
    public required string ProjectName { get; init; }
    public required Guid SenderId { get; init; }
    public required string SenderName { get; init; }
    public required string Title { get; init; }
    public required string Message { get; init; }
    public required List<Guid> RecipientIds { get; init; }
    public required DateTime SentAt { get; init; }
}
