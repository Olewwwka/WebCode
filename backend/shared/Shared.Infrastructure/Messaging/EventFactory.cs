using System.Text.Json;
using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public class EventFactory : IEventFactory
{
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly Dictionary<string, Type> _eventTypes;

    public EventFactory()
    {
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        
        _eventTypes = new Dictionary<string, Type>
        {
            
            { EventTypes.ProjectCreated, typeof(ProjectCreatedEvent) },
            { EventTypes.ProjectUpdated, typeof(ProjectUpdatedEvent) },
            { EventTypes.ProjectDeleted, typeof(ProjectDeletedEvent) },
            { EventTypes.ProjectMemberAdded, typeof(ProjectMemberAddedEvent) },
            { EventTypes.ProjectMemberRemoved, typeof(ProjectMemberRemovedEvent) },
            { EventTypes.ProjectMemberRoleChanged, typeof(ProjectMemberRoleChangedEvent) },
            
            
            { EventTypes.ProjectInvitationCreated, typeof(ProjectInvitationCreatedEvent) },
            { EventTypes.ProjectInvitationAccepted, typeof(ProjectInvitationAcceptedEvent) },
            { EventTypes.ProjectInvitationDeclined, typeof(ProjectInvitationDeclinedEvent) },
            
            
            { EventTypes.ProjectFileAdded, typeof(ProjectFileAddedEvent) },
            { EventTypes.ProjectFileDeleted, typeof(ProjectFileDeletedEvent) },
            
            
            { EventTypes.ChatCreated, typeof(ChatCreatedEvent) },
            { EventTypes.ChatDirectCreated, typeof(DirectChatCreatedEvent) },
            { EventTypes.ChatMessageSent, typeof(ChatMessageSentEvent) },
            { EventTypes.ChatMessageDelivered, typeof(ChatMessageDeliveredEvent) },
            { EventTypes.ChatMessageRead, typeof(ChatMessageReadEvent) },
            { EventTypes.ChatPresenceChanged, typeof(ChatPresenceChangedEvent) },
            { EventTypes.ChatMemberInvited, typeof(ChatMemberInvitedEvent) },
            { EventTypes.ChatMemberRemoved, typeof(ChatMemberRemovedEvent) },
            { EventTypes.ChatMessageMentioned, typeof(ChatMessageMentionedEvent) },
            { EventTypes.ChatThreadReply, typeof(ChatThreadReplyEvent) },
            
            
            { EventTypes.FriendRequestSent, typeof(FriendRequestSentEvent) },
            { EventTypes.FriendRequestAccepted, typeof(FriendRequestAcceptedEvent) },
            { EventTypes.FriendRequestDeclined, typeof(FriendRequestDeclinedEvent) },
            { EventTypes.FriendRemoved, typeof(FriendRemovedEvent) },
            
            
            { EventTypes.SubscriptionStarted, typeof(SubscriptionStartedEvent) },
            { EventTypes.SubscriptionEnded, typeof(SubscriptionEndedEvent) },
            { EventTypes.PaymentSuccess, typeof(PaymentSuccessEvent) },
            { EventTypes.PaymentFailed, typeof(PaymentFailedEvent) }
        };
    }

    public IEvent? CreateEvent(string eventType, string jsonPayload)
    {
        if (!_eventTypes.TryGetValue(eventType, out var type))
        {
            return null;
        }

        try
        {
            var @event = JsonSerializer.Deserialize(jsonPayload, type, _jsonOptions);
            return @event as IEvent;
        }
        catch
        {
            return null;
        }
    }
}

