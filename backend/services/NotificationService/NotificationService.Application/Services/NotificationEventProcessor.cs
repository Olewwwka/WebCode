using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Services;
using NotificationService.Core.Entities;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NotificationService.Application.Services;

public class NotificationEventProcessor
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationEventProcessor> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ITelegramService _telegramService;
    private readonly IUserService _userService;

    public NotificationEventProcessor(
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationEventProcessor> logger,
        ITelegramService telegramService,
        IUserService userService)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _telegramService = telegramService;
        _userService = userService;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task ProcessEventAsync(EventEnvelope envelope, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing event: {EventType}, EventId: {EventId}, PayloadType: {PayloadType}", 
            envelope.Type, envelope.EventId, envelope.Payload?.GetType().Name ?? "null");

        try
        {
            switch (envelope.Type)
        {

            case EventTypes.ChatMessageSent:
                await ProcessChatMessageSentAsync(envelope, cancellationToken);
                break;
            case EventTypes.ChatMessageMentioned:
                await ProcessChatMessageMentionedAsync(envelope, cancellationToken);
                break;
            case EventTypes.ChatThreadReply:
                await ProcessChatThreadReplyAsync(envelope, cancellationToken);
                break;
            case EventTypes.ChatMemberInvited:
                await ProcessChatMemberInvitedAsync(envelope, cancellationToken);
                break;
            case EventTypes.ChatMemberRemoved:
                await ProcessChatMemberRemovedAsync(envelope, cancellationToken);
                break;


            case EventTypes.ProjectInvitationCreated:
                await ProcessProjectInvitationCreatedAsync(envelope, cancellationToken);
                break;
            case EventTypes.ProjectInvitationAccepted:
                await ProcessProjectInvitationAcceptedAsync(envelope, cancellationToken);
                break;
            case EventTypes.ProjectInvitationDeclined:
                await ProcessProjectInvitationDeclinedAsync(envelope, cancellationToken);
                break;


            case EventTypes.FriendRequestSent:
                await ProcessFriendRequestSentAsync(envelope, cancellationToken);
                break;
            case EventTypes.FriendRequestAccepted:
                await ProcessFriendRequestAcceptedAsync(envelope, cancellationToken);
                break;
            case EventTypes.FriendRequestDeclined:
                await ProcessFriendRequestDeclinedAsync(envelope, cancellationToken);
                break;


            case EventTypes.ProjectMemberAdded:
                await ProcessProjectMemberAddedAsync(envelope, cancellationToken);
                break;
            case EventTypes.ProjectMemberRemoved:
                await ProcessProjectMemberRemovedAsync(envelope, cancellationToken);
                break;
            case EventTypes.ProjectMemberRoleChanged:
                await ProcessProjectMemberRoleChangedAsync(envelope, cancellationToken);
                break;


            case EventTypes.ProjectBroadcastNotification:
                await ProcessProjectBroadcastNotificationAsync(envelope, cancellationToken);
                break;
            default:
                _logger.LogWarning("Unknown event type: {EventType}", envelope.Type);
                break;
        }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing event {EventType}, EventId: {EventId}", envelope.Type, envelope.EventId);
            throw;
        }
    }

    private async Task ProcessChatMessageSentAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ChatMessageSentEvent>(envelope);
        if (evt == null)
            return;



    }

    private T? DeserializeEvent<T>(EventEnvelope envelope) where T : class
    {
        try
        {
            if (envelope.Payload is JsonElement jsonElement)
            {
                var jsonText = jsonElement.GetRawText();
                _logger.LogDebug("Deserializing {EventType} from JsonElement: {JsonText}", typeof(T).Name, jsonText);
                return JsonSerializer.Deserialize<T>(jsonText, _jsonOptions);
            }
            else if (envelope.Payload is T directEvent)
            {
                _logger.LogDebug("Event {EventType} already deserialized", typeof(T).Name);
                return directEvent;
            }
            else if (envelope.Payload != null)
            {

                var jsonText = JsonSerializer.Serialize(envelope.Payload, _jsonOptions);
                _logger.LogDebug("Deserializing {EventType} from serialized payload: {JsonText}", typeof(T).Name, jsonText);
                return JsonSerializer.Deserialize<T>(jsonText, _jsonOptions);
            }

            _logger.LogWarning("Cannot deserialize {EventType}: Payload is null or unknown type {PayloadType}", 
                typeof(T).Name, envelope.Payload?.GetType().Name ?? "null");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deserializing {EventType} from payload", typeof(T).Name);
            return null;
        }
    }

    private async Task ProcessChatMessageMentionedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ChatMessageMentionedEvent>(envelope);
        if (evt == null)
            return;

        foreach (var mentionedUserId in evt.MentionedUserIds)
        {
            if (mentionedUserId == evt.SenderId)
                continue;

        await CreateAndSendNotificationAsync(
            mentionedUserId,
            "chat.mentioned",
            $"Вас упомянули в чате",
            evt.Content.Length > 100 ? evt.Content.Substring(0, 100) + "..." : evt.Content,
            "chat",
            evt.ChatId,
            JsonSerializer.Serialize(new { messageId = evt.MessageId, senderId = evt.SenderId }),
            envelope.EventId,
            cancellationToken);
        }
    }

    private async Task ProcessChatThreadReplyAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ChatThreadReplyEvent>(envelope);
        if (evt == null)
            return;

        foreach (var participantId in evt.ThreadParticipantIds)
        {
            if (participantId == evt.SenderId)
                continue;

            await CreateAndSendNotificationAsync(
                participantId,
                "chat.thread.reply",
                "Новый ответ в треде",
                evt.Content.Length > 100 ? evt.Content.Substring(0, 100) + "..." : evt.Content,
                "chat",
                evt.ChatId,
                JsonSerializer.Serialize(new { threadId = evt.ThreadId, messageId = evt.MessageId, senderId = evt.SenderId }),
                envelope.EventId,
                cancellationToken);
        }
    }

    private async Task ProcessChatMemberInvitedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ChatMemberInvitedEvent>(envelope);
        if (evt == null)
            return;

        await CreateAndSendNotificationAsync(
            evt.InvitedUserId,
            "chat.member.invited",
            "Вас добавили в чат",
            $"Пользователь добавил вас в чат",
            "chat",
            evt.ChatId,
            JsonSerializer.Serialize(new { invitedBy = evt.InvitedByUserId }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessChatMemberRemovedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ChatMemberRemovedEvent>(envelope);
        if (evt == null)
            return;

        await CreateAndSendNotificationAsync(
            evt.RemovedUserId,
            "chat.member.removed",
            "Вас удалили из чата",
            $"Вы были удалены из чата",
            "chat",
            evt.ChatId,
            JsonSerializer.Serialize(new { removedBy = evt.RemovedByUserId }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessProjectInvitationCreatedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ProjectInvitationCreatedEvent>(envelope);
        if (evt == null)
            return;


        if (evt.InviteeId.HasValue)
        {
            await CreateAndSendNotificationAsync(
                evt.InviteeId.Value,
                "project.invitation.created",
                $"Приглашение в проект: {evt.ProjectName}",
                $"Вас пригласили в проект {evt.ProjectName}",
                "project",
                evt.ProjectId,
                JsonSerializer.Serialize(new { inviteId = evt.InviteId, inviterId = evt.InviterId, token = evt.Token, projectId = evt.ProjectId }),
                envelope.EventId,
                cancellationToken);
        }
    }

    private async Task ProcessProjectInvitationAcceptedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ProjectInvitationAcceptedEvent>(envelope);
        if (evt == null)
            return;


        await CreateAndSendNotificationAsync(
            evt.InviterId,
            "project.invitation.accepted",
            $"Приглашение принято: {evt.ProjectName}",
            $"Пользователь принял ваше приглашение в проект {evt.ProjectName}",
            "project",
            evt.ProjectId,
            JsonSerializer.Serialize(new { inviteId = evt.InviteId, inviteeId = evt.InviteeId }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessProjectInvitationDeclinedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ProjectInvitationDeclinedEvent>(envelope);
        if (evt == null)
            return;


        await CreateAndSendNotificationAsync(
            evt.InviterId,
            "project.invitation.declined",
            $"Приглашение отклонено: {evt.ProjectName}",
            $"Пользователь отклонил ваше приглашение в проект {evt.ProjectName}",
            "project",
            evt.ProjectId,
            JsonSerializer.Serialize(new { inviteId = evt.InviteId, inviteeId = evt.InviteeId }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessFriendRequestSentAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        _logger.LogInformation("ProcessFriendRequestSentAsync called. Payload type: {PayloadType}", 
            envelope.Payload?.GetType().Name ?? "null");

        var evt = DeserializeEvent<FriendRequestSentEvent>(envelope);

        if (evt == null)
        {
            _logger.LogWarning("Failed to deserialize FriendRequestSentEvent from envelope. Payload type: {PayloadType}", 
                envelope.Payload?.GetType().Name ?? "null");
            return;
        }

        _logger.LogInformation("Processing FriendRequestSentEvent: FromUserId={FromUserId}, ToUserId={ToUserId}, RequestId={RequestId}, FromUserName={FromUserName}",
            evt.FromUserId, evt.ToUserId, evt.RequestId, evt.FromUserName);

        await CreateAndSendNotificationAsync(
            evt.ToUserId,
            "friend.request.sent",
            $"Заявка в друзья от {evt.FromUserName}",
            $"{evt.FromUserName} хочет добавить вас в друзья",
            "friend",
            evt.FromUserId,
            JsonSerializer.Serialize(new { requestId = evt.RequestId }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessFriendRequestAcceptedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<FriendRequestAcceptedEvent>(envelope);
        if (evt == null)
            return;


        await CreateAndSendNotificationAsync(
            evt.UserAId,
            "friend.request.accepted",
            $"{evt.UserBName} принял(а) вашу заявку",
            $"{evt.UserBName} теперь в вашем списке друзей",
            "friend",
            evt.UserBId,
            JsonSerializer.Serialize(new { requestId = evt.RequestId }),
            envelope.EventId,
            cancellationToken);

        await CreateAndSendNotificationAsync(
            evt.UserBId,
            "friend.request.accepted",
            $"{evt.UserAName} принял(а) вашу заявку",
            $"{evt.UserAName} теперь в вашем списке друзей",
            "friend",
            evt.UserAId,
            JsonSerializer.Serialize(new { requestId = evt.RequestId }),
            envelope.EventId + "_b", 
            cancellationToken);
    }

    private async Task ProcessFriendRequestDeclinedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<FriendRequestDeclinedEvent>(envelope);
        if (evt == null)
            return;

        await CreateAndSendNotificationAsync(
            evt.FromUserId,
            "friend.request.declined",
            $"Заявка отклонена",
            $"{evt.FromUserName} отклонил(а) вашу заявку в друзья",
            "friend",
            evt.ToUserId,
            JsonSerializer.Serialize(new { requestId = evt.RequestId }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessProjectMemberAddedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ProjectMemberAddedEvent>(envelope);
        if (evt == null)
            return;


        await CreateAndSendNotificationAsync(
            evt.UserId,
            "project.member.added",
            "Вас добавили в проект",
            $"Вы были добавлены в проект",
            "project",
            evt.ProjectId,
            JsonSerializer.Serialize(new { addedBy = evt.AddedBy, role = evt.Role }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessProjectMemberRemovedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ProjectMemberRemovedEvent>(envelope);
        if (evt == null)
            return;

        await CreateAndSendNotificationAsync(
            evt.UserId,
            "project.member.removed",
            "Вас удалили из проекта",
            $"Вы были удалены из проекта",
            "project",
            evt.ProjectId,
            JsonSerializer.Serialize(new { removedBy = evt.RemovedBy }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessProjectMemberRoleChangedAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ProjectMemberRoleChangedEvent>(envelope);
        if (evt == null)
            return;

        await CreateAndSendNotificationAsync(
            evt.UserId,
            "project.member.role.changed",
            "Изменена роль в проекте",
            $"Ваша роль в проекте изменена с {evt.OldRole} на {evt.NewRole}",
            "project",
            evt.ProjectId,
            JsonSerializer.Serialize(new { updatedBy = evt.UpdatedBy, oldRole = evt.OldRole, newRole = evt.NewRole }),
            envelope.EventId,
            cancellationToken);
    }

    private async Task ProcessProjectBroadcastNotificationAsync(EventEnvelope envelope, CancellationToken cancellationToken)
    {
        var evt = DeserializeEvent<ProjectBroadcastNotificationEvent>(envelope);
        if (evt == null)
            return;

        _logger.LogInformation("Processing broadcast notification for project {ProjectId} with {Count} recipients", 
            evt.ProjectId, evt.RecipientIds.Count);


        foreach (var recipientId in evt.RecipientIds)
        {
            try
            {
                await CreateAndSendNotificationAsync(
                    recipientId,
                    "project.broadcast",
                    evt.Title,
                    $"[{evt.ProjectName}] {evt.Message}",
                    "project",
                    evt.ProjectId,
                    JsonSerializer.Serialize(new { senderId = evt.SenderId, projectName = evt.ProjectName }),
                    $"{envelope.EventId}_{recipientId}", 
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending broadcast notification to user {UserId}", recipientId);

            }
        }
    }

    private async Task CreateAndSendNotificationAsync(
        Guid userId,
        string type,
        string title,
        string body,
        string? entityType = null,
        Guid? entityId = null,
        string? metadata = null,
        string? eventId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating notification for userId={UserId}, type={Type}, eventId={EventId}", userId, type, eventId);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var hubClient = scope.ServiceProvider.GetRequiredService<INotificationHubClient>();

            await notificationService.CreateNotificationAsync(
                userId,
                type,
                title,
                body,
                entityType,
                entityId,
                metadata,
                eventId,
                cancellationToken);

            _logger.LogInformation("Notification created successfully for userId={UserId}", userId);


            var notification = new
            {
                userId = userId.ToString(),
                type,
                title,
                body,
                entityType,
                entityId = entityId?.ToString(),
                metadata,
                status = NotificationStatus.Unread,
                createdAt = DateTime.UtcNow,
                eventId
            };

            await hubClient.SendNotificationToUserAsync(userId, notification, cancellationToken);
            _logger.LogInformation("Notification sent via SignalR to userId={UserId}", userId);


            try
            {
                var telegramId = await _userService.GetTelegramIdAsync(userId, cancellationToken);
                if (!string.IsNullOrEmpty(telegramId))
                {
                    await _telegramService.SendMessageAsync(telegramId, title, body, cancellationToken);
                    _logger.LogInformation("Telegram notification sent to userId={UserId}", userId);
                }
            }
            catch (Exception telegramEx)
            {
                _logger.LogWarning(telegramEx, "Failed to send Telegram notification to userId={UserId}", userId);

            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating/sending notification for userId={UserId}, type={Type}", userId, type);
            throw;
        }
    }
}
