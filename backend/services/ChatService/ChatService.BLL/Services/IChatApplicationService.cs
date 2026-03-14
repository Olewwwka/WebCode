using ChatService.BLL.Models;
using ChatService.DAL.Entities;

namespace ChatService.BLL.Services;

public interface IChatApplicationService
{
    Task<Conversation> EnsureProjectChatAsync(Guid projectId, IEnumerable<Guid> participantIds, CancellationToken cancellationToken);
    Task<Conversation> EnsureDirectChatAsync(Guid userId, Guid targetUserId, CancellationToken cancellationToken);
    Task<Message> SendMessageAsync(Guid chatId, Guid senderId, string content, CancellationToken cancellationToken);
    Task<List<Conversation>> GetUserChatsAsync(Guid userId, CancellationToken cancellationToken);
    Task<List<Message>> GetMessagesAsync(Guid chatId, int take, DateTime? before, CancellationToken cancellationToken);
    Task MarkReadAsync(Guid chatId, Guid userId, DateTime readAt, CancellationToken cancellationToken);
    Task UpdatePresenceAsync(Guid userId, bool isOnline, DateTime? lastSeenAt, CancellationToken cancellationToken);
}
