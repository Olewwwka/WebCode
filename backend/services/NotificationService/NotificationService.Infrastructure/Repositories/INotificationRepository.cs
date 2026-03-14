using NotificationService.Core.Entities;

namespace NotificationService.Infrastructure.Repositories;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Notification>> GetByUserIdAsync(
        Guid userId,
        NotificationStatus? status = null,
        int? limit = null,
        DateTime? cursor = null,
        CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Notification> AddAsync(Notification notification, CancellationToken cancellationToken = default);
    Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(Guid userId, DateTime? before = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEventIdAsync(string eventId, CancellationToken cancellationToken = default);
}
