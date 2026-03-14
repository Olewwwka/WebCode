using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public class QueueConfiguration
{
    public required string QueueName { get; init; }
    public required string ServiceName { get; init; }
    public required string Exchange { get; init; }
    public required string RoutingKeyPattern { get; init; }
}

public static class QueueConfigurations
{
    public static QueueConfiguration FileServiceProjectEvents => new()
    {
        QueueName = "filesvc.project-events",
        ServiceName = "FileService",
        Exchange = Exchanges.ProjectEvents,
        RoutingKeyPattern = "project.*"
    };

    public static QueueConfiguration CommunicationServiceChatEvents => new()
    {
        QueueName = "commsvc.chat-events",
        ServiceName = "CommunicationService",
        Exchange = Exchanges.ProjectEvents,
        RoutingKeyPattern = "project.member.*"
    };

    public static QueueConfiguration SubscriptionServicePaymentEvents => new()
    {
        QueueName = "subs.payment-events",
        ServiceName = "SubscriptionService",
        Exchange = Exchanges.SubscriptionEvents,
        RoutingKeyPattern = "*"
    };

    public static QueueConfiguration NotificationServiceAllEvents => new()
    {
        QueueName = "notif.all-events",
        ServiceName = "NotificationService",
        Exchange = Exchanges.ProjectEvents,
        RoutingKeyPattern = "*"
    };

    public static QueueConfiguration ChatServiceProjectEvents => new()
    {
        QueueName = "chat.project-events",
        ServiceName = "ChatService",
        Exchange = Exchanges.ProjectEvents,
        RoutingKeyPattern = "project.*"
    };
}

