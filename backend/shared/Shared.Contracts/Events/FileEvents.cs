namespace Shared.Contracts.Events;

public class ProjectFileAddedEvent : IEvent
{
    public string EventType => EventTypes.ProjectFileAdded;
    public int SchemaVersion => 1;

    public required Guid FileId { get; init; }
    public required Guid ProjectId { get; init; }
    public required string Filename { get; init; }
    public required string Path { get; init; }
    public required long Size { get; init; }
    public required Guid UploaderId { get; init; }
    public required DateTime CreatedAt { get; init; }
}

public class ProjectFileDeletedEvent : IEvent
{
    public string EventType => EventTypes.ProjectFileDeleted;
    public int SchemaVersion => 1;

    public required Guid FileId { get; init; }
    public required Guid ProjectId { get; init; }
    public required string Filename { get; init; }
    public required string Path { get; init; }
    public required Guid DeletedBy { get; init; }
    public required DateTime DeletedAt { get; init; }
}

