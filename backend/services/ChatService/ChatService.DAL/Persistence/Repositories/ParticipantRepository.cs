using ChatService.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatService.DAL.Persistence.Repositories;

public class ParticipantRepository : IParticipantRepository
{
    private readonly ChatDbContext _context;

    public ParticipantRepository(ChatDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Participant participant, CancellationToken cancellationToken = default)
    {
        await _context.Participants.AddAsync(participant, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(Participant participant, CancellationToken cancellationToken = default)
    {
        _context.Participants.Remove(participant);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Participant?> GetAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Participants
            .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId, cancellationToken);
    }

    public async Task<List<Participant>> GetParticipantsAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        return await _context.Participants
            .Where(p => p.ConversationId == conversationId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Participant>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Participants
            .Where(p => p.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
