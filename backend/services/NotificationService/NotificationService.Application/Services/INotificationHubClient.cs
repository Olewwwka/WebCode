namespace NotificationService.Application.Services;

public interface INotificationHubClient
{
    Task SendNotificationToUserAsync(Guid userId, object notification, CancellationToken cancellationToken = default);
}
