namespace Shared.Contracts.Events;

public class ProjectInvitationCreatedEvent : IEvent
{
    public string EventType => EventTypes.ProjectInvitationCreated;
    public int SchemaVersion => 1;

    public required Guid InviteId { get; init; }
    public required Guid ProjectId { get; init; }
    public required Guid InviterId { get; init; }
    public required string InviteeEmail { get; init; }
    public Guid? InviteeId { get; init; }
    public required string ProjectName { get; init; }
    public required string Token { get; init; }
    public required DateTime CreatedAt { get; init; }
}

public class ProjectInvitationAcceptedEvent : IEvent
{
    public string EventType => EventTypes.ProjectInvitationAccepted;
    public int SchemaVersion => 1;

    public required Guid InviteId { get; init; }
    public required Guid ProjectId { get; init; }
    public required Guid InviterId { get; init; }
    public required Guid InviteeId { get; init; }
    public required string ProjectName { get; init; }
    public required DateTime AcceptedAt { get; init; }
}

public class ProjectInvitationDeclinedEvent : IEvent
{
    public string EventType => EventTypes.ProjectInvitationDeclined;
    public int SchemaVersion => 1;

    public required Guid InviteId { get; init; }
    public required Guid ProjectId { get; init; }
    public required Guid InviterId { get; init; }
    public required Guid InviteeId { get; init; }
    public required string ProjectName { get; init; }
    public required DateTime DeclinedAt { get; init; }
}
