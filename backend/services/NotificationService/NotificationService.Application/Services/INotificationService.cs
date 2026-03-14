using NotificationService.Core.Entities;

namespace NotificationService.Application.Services;

public interface INotificationService
{
    Task CreateNotificationAsync(
        Guid userId,
        string type,
        string title,
        string body,
        string? entityType = null,
        Guid? entityId = null,
        string? metadata = null,
        string? eventId = null,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<Notification>> GetNotificationsAsync(
        Guid userId,
        NotificationStatus? status = null,
        int? limit = null,
        DateTime? cursor = null,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(Guid notificationId, CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(Guid userId, DateTime? before = null, CancellationToken cancellationToken = default);
}
