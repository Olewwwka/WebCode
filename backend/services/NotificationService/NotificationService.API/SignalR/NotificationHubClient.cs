using Microsoft.AspNetCore.SignalR;
using NotificationService.Application.Services;

namespace NotificationService.API.SignalR;

public class NotificationHubClient : INotificationHubClient
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public NotificationHubClient(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendNotificationToUserAsync(Guid userId, object notification, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.Group($"user_{userId}").SendAsync("NotificationReceived", notification, cancellationToken);
    }
}
