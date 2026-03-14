using Microsoft.EntityFrameworkCore;
using ProjectService.Core.Abstractions;
using ProjectService.Core.Entities;
using ProjectService.Core.Enums;
using ProjectService.Infrastructure;

namespace ProjectService.Infrastructure.Repositories;

public class ProjectInviteRepository : RepositoryBase<ProjectInvite>, IProjectInviteRepository
{
    public ProjectInviteRepository(ProjectServiceDbContext context) : base(context)
    {
    }

    public async Task<ProjectInvite?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(i => i.Token == token, cancellationToken);
    }

    public async Task<ProjectInvite?> GetByProjectAndInviteeIdAsync(Guid projectId, Guid inviteeId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(i => i.ProjectId == projectId && i.InviteeId == inviteeId)
            .OrderByDescending(i => i.SentAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<ProjectInvite>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(i => i.ProjectId == projectId)
            .OrderByDescending(i => i.SentAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ProjectInvite>> GetIncomingInvitesAsync(Guid userId, string? userEmail = null, CancellationToken cancellationToken = default)
    {

        var invitesByUserId = _dbSet
            .Include(i => i.Project)
            .Where(i => i.InviteeId == userId)
            .Where(i => i.Status == ProjectInviteStatus.Invited)
            .Where(i => i.ExpiresAt > DateTime.UtcNow);


        if (!string.IsNullOrWhiteSpace(userEmail))
        {
            var invitesByEmail = _dbSet
                .Include(i => i.Project)
                .Where(i => i.InviteeId == null)
                .Where(i => i.InviteeEmail.ToLower() == userEmail.ToLower())
                .Where(i => i.Status == ProjectInviteStatus.Invited)
                .Where(i => i.ExpiresAt > DateTime.UtcNow);


            return await invitesByUserId
                .Union(invitesByEmail)
                .OrderByDescending(i => i.SentAt)
                .ToListAsync(cancellationToken);
        }


        return await invitesByUserId
            .OrderByDescending(i => i.SentAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ProjectInvite>> GetOutgoingInvitesAsync(Guid userId, Guid? projectId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(i => i.Project)
            .Where(i => i.InviterId == userId);

        if (projectId.HasValue)
        {
            query = query.Where(i => i.ProjectId == projectId.Value);
        }

        return await query
            .OrderByDescending(i => i.SentAt)
            .ToListAsync(cancellationToken);
    }
}

