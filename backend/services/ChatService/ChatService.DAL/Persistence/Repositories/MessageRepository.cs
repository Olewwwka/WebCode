using ChatService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatService.DAL.Persistence.Repositories;

public class MessageRepository : IMessageRepository
{
    private readonly ChatDbContext _context;

    public MessageRepository(ChatDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Message message, CancellationToken cancellationToken = default)
    {
        await _context.Messages.AddAsync(message, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Message>> GetMessagesAsync(Guid conversationId, int take, DateTime? before, CancellationToken cancellationToken = default)
    {
        var query = _context.Messages
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.CreatedAt);

        if (before.HasValue)
        {
            query = query.Where(m => m.CreatedAt < before.Value)
                         .OrderByDescending(m => m.CreatedAt);
        }

        return await query
            .Take(take)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
