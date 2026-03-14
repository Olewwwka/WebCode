using ProjectService.Core.Entities;

namespace ProjectService.Core.Abstractions;

public interface IProjectInviteRepository : IRepository<ProjectInvite>
{
    Task<ProjectInvite?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<ProjectInvite?> GetByProjectAndInviteeIdAsync(Guid projectId, Guid inviteeId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProjectInvite>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProjectInvite>> GetIncomingInvitesAsync(Guid userId, string? userEmail = null, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProjectInvite>> GetOutgoingInvitesAsync(Guid userId, Guid? projectId = null, CancellationToken cancellationToken = default);
}

