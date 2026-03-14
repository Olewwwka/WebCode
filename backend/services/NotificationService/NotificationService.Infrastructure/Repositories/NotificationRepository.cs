using Microsoft.EntityFrameworkCore;
using NotificationService.Core.Entities;
using NotificationService.Infrastructure;

namespace NotificationService.Infrastructure.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly NotificationServiceDbContext _context;

    public NotificationRepository(NotificationServiceDbContext context)
    {
        _context = context;
    }

    public async Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<IEnumerable<Notification>> GetByUserIdAsync(
        Guid userId,
        NotificationStatus? status = null,
        int? limit = null,
        DateTime? cursor = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Notifications
            .Where(n => n.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(n => n.Status == status.Value);
        }

        if (cursor.HasValue)
        {
            query = query.Where(n => n.CreatedAt < cursor.Value);
        }

        query = query.OrderByDescending(n => n.CreatedAt);

        if (limit.HasValue)
        {
            query = query.Take(limit.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .CountAsync(n => n.UserId == userId && n.Status == NotificationStatus.Unread, cancellationToken);
    }

    public async Task<Notification> AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        await _context.Notifications.AddAsync(notification, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return notification;
    }

    public async Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        _context.Notifications.Update(notification);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var notification = await GetByIdAsync(id, cancellationToken);
        if (notification != null && notification.Status == NotificationStatus.Unread)
        {
            notification.Status = NotificationStatus.Read;
            notification.ReadAt = DateTime.UtcNow;
            await UpdateAsync(notification, cancellationToken);
        }
    }

    public async Task MarkAllAsReadAsync(Guid userId, DateTime? before = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Notifications
            .Where(n => n.UserId == userId && n.Status == NotificationStatus.Unread);

        if (before.HasValue)
        {
            query = query.Where(n => n.CreatedAt <= before.Value);
        }

        var notifications = await query.ToListAsync(cancellationToken);
        foreach (var notification in notifications)
        {
            notification.Status = NotificationStatus.Read;
            notification.ReadAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistsByEventIdAsync(string eventId, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .AnyAsync(n => n.EventId == eventId, cancellationToken);
    }
}
