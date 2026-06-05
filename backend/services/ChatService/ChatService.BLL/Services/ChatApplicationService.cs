using ChatService.DAL.Entities;
using ChatService.DAL.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Contracts.Events;
using Shared.Infrastructure.Messaging;

namespace ChatService.BLL.Services;

public class ChatApplicationService : IChatApplicationService
{
    private readonly IConversationRepository _conversations;
    private readonly IParticipantRepository _participants;
    private readonly IMessageRepository _messages;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ChatApplicationService> _logger;

    public ChatApplicationService(
        IConversationRepository conversations,
        IParticipantRepository participants,
        IMessageRepository messages,
        IServiceProvider serviceProvider,
        ILogger<ChatApplicationService> logger)
    {
        _conversations = conversations;
        _participants = participants;
        _messages = messages;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<Conversation> EnsureProjectChatAsync(Guid projectId, IEnumerable<Guid> participantIds, CancellationToken cancellationToken)
    {
        var conversation = await _conversations.GetProjectConversationAsync(projectId, cancellationToken);
        if (conversation == null)
        {
            conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                Type = ConversationType.Project,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var participantId in participantIds.Distinct())
            {
                conversation.Participants.Add(new Participant
                {
                    Id = Guid.NewGuid(),
                    ConversationId = conversation.Id,
                    UserId = participantId,
                    JoinedAt = DateTime.UtcNow
                });
            }

            await _conversations.AddAsync(conversation, cancellationToken);

            await PublishSafelyAsync(new ChatCreatedEvent
            {
                ChatId = conversation.Id,
                ChatType = "project",
                ProjectId = projectId,
                ParticipantIds = participantIds.Distinct().ToList(),
                CreatedAt = conversation.CreatedAt
            }, cancellationToken);
        }
        else
        {
            var existing = conversation.Participants.Select(p => p.UserId).ToHashSet();
            foreach (var participantId in participantIds)
            {
                if (!existing.Contains(participantId))
                {
                    await _participants.AddAsync(new Participant
                    {
                        Id = Guid.NewGuid(),
                        ConversationId = conversation.Id,
                        UserId = participantId,
                        JoinedAt = DateTime.UtcNow
                    }, cancellationToken);
                }
            }
        }

        return conversation;
    }

    public async Task<Conversation> EnsureDirectChatAsync(Guid userId, Guid targetUserId, CancellationToken cancellationToken)
    {
        var conversation = await _conversations.GetDirectConversationAsync(userId, targetUserId, cancellationToken);
        if (conversation != null)
        {
            return conversation;
        }

        conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            Type = ConversationType.Direct,
            CreatedAt = DateTime.UtcNow
        };

        conversation.Participants.Add(new Participant
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            UserId = userId,
            JoinedAt = DateTime.UtcNow
        });
        conversation.Participants.Add(new Participant
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            UserId = targetUserId,
            JoinedAt = DateTime.UtcNow
        });

        await _conversations.AddAsync(conversation, cancellationToken);

        await PublishSafelyAsync(new DirectChatCreatedEvent
        {
            ChatId = conversation.Id,
            UserAId = userId,
            UserBId = targetUserId,
            CreatedAt = conversation.CreatedAt
        }, cancellationToken);

        return conversation;
    }

    public async Task<Message> SendMessageAsync(Guid chatId, Guid senderId, string content, CancellationToken cancellationToken)
    {
        var conversation = await _conversations.GetByIdAsync(chatId, cancellationToken)
            ?? throw new InvalidOperationException("Conversation not found");

        if (!conversation.Participants.Any(p => p.UserId == senderId))
        {
            throw new InvalidOperationException("Sender is not a participant");
        }

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = chatId,
            SenderId = senderId,
            Content = content,
            CreatedAt = DateTime.UtcNow
        };

        await _messages.AddAsync(message, cancellationToken);

        await PublishSafelyAsync(new ChatMessageSentEvent
        {
            ChatId = chatId,
            MessageId = message.Id,
            SenderId = senderId,
            Content = content,
            SentAt = message.CreatedAt
        }, cancellationToken);

        return message;
    }

    public Task<List<Conversation>> GetUserChatsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _conversations.GetUserConversationsAsync(userId, cancellationToken);
    }

    public Task<List<Message>> GetMessagesAsync(Guid chatId, int take, DateTime? before, CancellationToken cancellationToken)
    {
        return _messages.GetMessagesAsync(chatId, take, before, cancellationToken);
    }

    public async Task MarkReadAsync(Guid chatId, Guid userId, DateTime readAt, CancellationToken cancellationToken)
    {
        var participant = await _participants.GetAsync(chatId, userId, cancellationToken);
        if (participant == null)
        {
            return;
        }

        participant.LastReadAt = readAt;
        await _participants.SaveChangesAsync(cancellationToken);

        await PublishSafelyAsync(new ChatMessageReadEvent
        {
            ChatId = chatId,
            MessageId = Guid.Empty,
            UserId = userId,
            ReadAt = readAt
        }, cancellationToken);
    }

    public async Task UpdatePresenceAsync(Guid userId, bool isOnline, DateTime? lastSeenAt, CancellationToken cancellationToken)
    {
        var records = await _participants.GetByUserAsync(userId, cancellationToken);
        foreach (var participant in records)
        {
            participant.IsOnline = isOnline;
            participant.LastSeenAt = lastSeenAt;
        }

        await _participants.SaveChangesAsync(cancellationToken);

        await PublishSafelyAsync(new ChatPresenceChangedEvent
        {
            UserId = userId,
            IsOnline = isOnline,
            LastSeenAt = lastSeenAt,
            ChangedAt = DateTime.UtcNow
        }, cancellationToken);
    }

    private async Task PublishSafelyAsync(IEvent @event, CancellationToken cancellationToken)
    {
        try
        {
            var eventPublisher = _serviceProvider.GetRequiredService<IEventPublisher>();
            await eventPublisher.PublishAsync(@event, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to publish chat event {EventType}. Continuing without broker delivery.",
                @event.EventType);
        }
    }
}
