namespace Shared.Contracts.Events;

public static class EventTypes
{
    public const string ProjectCreated = "project.created";
    public const string ProjectUpdated = "project.updated";
    public const string ProjectDeleted = "project.deleted";
    public const string ProjectMemberAdded = "project.member.added";
    public const string ProjectMemberRemoved = "project.member.removed";
    public const string ProjectMemberRoleChanged = "project.member.role.changed";

    public const string ProjectFileAdded = "project.file.added";
    public const string ProjectFileDeleted = "project.file.deleted";

    public const string SubscriptionStarted = "subscription.started";
    public const string SubscriptionEnded = "subscription.ended";
    public const string PaymentSuccess = "payment.success";
    public const string PaymentFailed = "payment.failed";

    public const string ChatCreated = "chat.created";
    public const string ChatDirectCreated = "chat.direct.created";
    public const string ChatMessageSent = "chat.message.sent";
    public const string ChatMessageDelivered = "chat.message.delivered";
    public const string ChatMessageRead = "chat.message.read";
    public const string ChatPresenceChanged = "chat.presence.changed";
    public const string ChatMemberInvited = "chat.member.invited";
    public const string ChatMemberRemoved = "chat.member.removed";
    public const string ChatMessageMentioned = "chat.message.mentioned";
    public const string ChatThreadReply = "chat.thread.reply";

    public const string ProjectBroadcastNotification = "project.broadcast.notification";

    public const string ProjectInvitationCreated = "project.invitation.created";
    public const string ProjectInvitationAccepted = "project.invitation.accepted";
    public const string ProjectInvitationDeclined = "project.invitation.declined";

    public const string FriendRequestSent = "friend.request.sent";
    public const string FriendRequestAccepted = "friend.request.accepted";
    public const string FriendRequestDeclined = "friend.request.declined";
    public const string FriendRemoved = "friend.removed";

    public const string SystemAlert = "system.alert";
}

public static class Exchanges
{
    public const string ProjectEvents = "project.events";
    public const string FileEvents = "file.events";
    public const string SubscriptionEvents = "subscription.events";
    public const string ChatEvents = "chat.events";
    public const string FriendEvents = "friend.events";
    public const string NotificationEvents = "notification.events";
}
