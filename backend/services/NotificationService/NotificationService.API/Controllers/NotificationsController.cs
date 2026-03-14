using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Services;
using NotificationService.Core.Entities;
using System.Security.Claims;

namespace NotificationService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? throw new UnauthorizedAccessException("User ID not found");
        return Guid.Parse(userIdClaim);
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] string? status = null,
        [FromQuery] int? limit = 20,
        [FromQuery] DateTime? cursor = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        NotificationStatus? notificationStatus = null;
        
        if (!string.IsNullOrEmpty(status))
        {
            if (Enum.TryParse<NotificationStatus>(status, true, out var parsedStatus))
            {
                notificationStatus = parsedStatus;
            }
        }

        var notifications = await _notificationService.GetNotificationsAsync(
            userId,
            notificationStatus,
            limit,
            cursor,
            cancellationToken);

        return Ok(notifications);
    }

    [HttpGet("unread/count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var count = await _notificationService.GetUnreadCountAsync(userId, cancellationToken);
        return Ok(new { count });
    }

    [HttpPost("{id}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        await _notificationService.MarkAsReadAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead(
        [FromQuery] DateTime? before = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        await _notificationService.MarkAllAsReadAsync(userId, before, cancellationToken);
        return NoContent();
    }
}
