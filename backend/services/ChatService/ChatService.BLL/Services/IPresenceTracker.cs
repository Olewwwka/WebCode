namespace ChatService.BLL.Services;

public interface IPresenceTracker
{
    Task UserConnectedAsync(Guid userId);
    Task UserDisconnectedAsync(Guid userId);
    Task<bool> IsOnlineAsync(Guid userId);
    Task<HashSet<Guid>> GetOnlineUsersAsync();
}
