using System.Security.Claims;
using ChatService.BLL.Models;
using ChatService.BLL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChatService.API.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IChatApplicationService _chatService;
    private readonly IPresenceTracker _presenceTracker;

    public ChatHub(IChatApplicationService chatService, IPresenceTracker presenceTracker)
    {
        _chatService = chatService;
        _presenceTracker = presenceTracker;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        if (userId == Guid.Empty)
        {
            await base.OnConnectedAsync();
            return;
        }

        await _presenceTracker.UserConnectedAsync(userId);
        await _chatService.UpdatePresenceAsync(userId, true, null, Context.ConnectionAborted);
        await Clients.All.SendAsync("presenceUpdated", new { userId, isOnline = true });

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetUserId();
        if (userId != Guid.Empty)
        {
            await _presenceTracker.UserDisconnectedAsync(userId);
            await _chatService.UpdatePresenceAsync(userId, false, DateTime.UtcNow, Context.ConnectionAborted);
            await Clients.All.SendAsync("presenceUpdated", new { userId, isOnline = false, lastSeenAt = DateTime.UtcNow });
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinChat(Guid chatId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, chatId.ToString());
    }

    public async Task LeaveChat(Guid chatId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, chatId.ToString());
    }

    public async Task SendMessage(Guid chatId, string content)
    {
        var userId = GetUserId();
        var message = await _chatService.SendMessageAsync(chatId, userId, content, Context.ConnectionAborted);

        var payload = new MessageDto(message.Id, message.SenderId, message.Content, message.CreatedAt);
        await Clients.Group(chatId.ToString()).SendAsync("messageReceived", chatId, payload);
    }

    public async Task MarkRead(Guid chatId, DateTime readAt)
    {
        var userId = GetUserId();
        await _chatService.MarkReadAsync(chatId, userId, readAt, Context.ConnectionAborted);
        await Clients.Group(chatId.ToString()).SendAsync("messageRead", new { chatId, userId, readAt });
    }

    private Guid GetUserId()
    {
        var sub = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? Context.User?.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}
