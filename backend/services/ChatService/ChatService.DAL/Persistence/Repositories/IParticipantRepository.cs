using ChatService.DAL.Entities;

namespace ChatService.DAL.Persistence.Repositories;

public interface IParticipantRepository
{
    Task AddAsync(Participant participant, CancellationToken cancellationToken = default);
    Task RemoveAsync(Participant participant, CancellationToken cancellationToken = default);
    Task<Participant?> GetAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken = default);
    Task<List<Participant>> GetParticipantsAsync(Guid conversationId, CancellationToken cancellationToken = default);
    Task<List<Participant>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
