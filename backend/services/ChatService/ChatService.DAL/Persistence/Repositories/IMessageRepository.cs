using ChatService.DAL.Entities;

namespace ChatService.DAL.Persistence.Repositories;

public interface IMessageRepository
{
    Task AddAsync(Message message, CancellationToken cancellationToken = default);
    Task<List<Message>> GetMessagesAsync(Guid conversationId, int take, DateTime? before, CancellationToken cancellationToken = default);
}
