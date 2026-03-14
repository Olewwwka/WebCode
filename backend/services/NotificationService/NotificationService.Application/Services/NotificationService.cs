using NotificationService.Core.Entities;
using NotificationService.Infrastructure.Repositories;

namespace NotificationService.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _repository;

    public NotificationService(INotificationRepository repository)
    {
        _repository = repository;
    }

    public async Task CreateNotificationAsync(
        Guid userId,
        string type,
        string title,
        string body,
        string? entityType = null,
        Guid? entityId = null,
        string? metadata = null,
        string? eventId = null,
        CancellationToken cancellationToken = default)
    {
        
        if (!string.IsNullOrEmpty(eventId))
        {
            var exists = await _repository.ExistsByEventIdAsync(eventId, cancellationToken);
            if (exists)
            {
                return; 
            }
        }

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            EntityType = entityType,
            EntityId = entityId,
            Metadata = metadata,
            Status = NotificationStatus.Unread,
            CreatedAt = DateTime.UtcNow,
            EventId = eventId ?? Guid.NewGuid().ToString()
        };

        await _repository.AddAsync(notification, cancellationToken);
    }

    public async Task<IEnumerable<Notification>> GetNotificationsAsync(
        Guid userId,
        NotificationStatus? status = null,
        int? limit = null,
        DateTime? cursor = null,
        CancellationToken cancellationToken = default)
    {
        return await _repository.GetByUserIdAsync(userId, status, limit, cursor, cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _repository.GetUnreadCountAsync(userId, cancellationToken);
    }

    public async Task MarkAsReadAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        await _repository.MarkAsReadAsync(notificationId, cancellationToken);
    }

    public async Task MarkAllAsReadAsync(Guid userId, DateTime? before = null, CancellationToken cancellationToken = default)
    {
        await _repository.MarkAllAsReadAsync(userId, before, cancellationToken);
    }
}
