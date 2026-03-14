using System.Collections.Concurrent;

namespace ChatService.BLL.Services;

public class PresenceTracker : IPresenceTracker
{
    private readonly ConcurrentDictionary<Guid, int> _connections = new();

    public Task UserConnectedAsync(Guid userId)
    {
        _connections.AddOrUpdate(userId, 1, (_, count) => count + 1);
        return Task.CompletedTask;
    }

    public Task UserDisconnectedAsync(Guid userId)
    {
        _connections.AddOrUpdate(userId, 0, (_, count) => Math.Max(0, count - 1));
        if (_connections.TryGetValue(userId, out var count) && count <= 0)
        {
            _connections.TryRemove(userId, out _);
        }
        return Task.CompletedTask;
    }

    public Task<bool> IsOnlineAsync(Guid userId)
    {
        return Task.FromResult(_connections.ContainsKey(userId));
    }

    public Task<HashSet<Guid>> GetOnlineUsersAsync()
    {
        return Task.FromResult(_connections.Keys.ToHashSet());
    }
}
