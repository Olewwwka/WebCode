using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

namespace WebCode.API.Hubs;

public class IdeHub : Hub
{
    private static readonly ConcurrentDictionary<string, User> ConnectedUsers = new();
    private static readonly ConcurrentDictionary<string, List<CursorPosition>> UserCursors = new();

    public async Task JoinRoom(User user)
    {
        Console.WriteLine($"Пользователь {user.Name} (ID: {user.Id}) присоединился. ConnectionId: {Context.ConnectionId}");
        
        ConnectedUsers[Context.ConnectionId] = user;
        UserCursors[Context.ConnectionId] = new List<CursorPosition>();
        
        await Groups.AddToGroupAsync(Context.ConnectionId, "IDE");
        await Clients.Group("IDE").SendAsync("UserJoined", user);
        
        var allUsers = ConnectedUsers.Values.ToList();
        await Clients.Caller.SendAsync("UsersList", allUsers);
        
        Console.WriteLine($"Всего подключенных пользователей: {ConnectedUsers.Count}");
    }

    public async Task SendCursorPosition(CursorPosition cursorPosition)
    {
        if (UserCursors.TryGetValue(Context.ConnectionId, out var cursors))
        {
            var existingCursor = cursors.FirstOrDefault(c => c.File == cursorPosition.File);
            if (existingCursor != null)
            {
                cursors.Remove(existingCursor);
            }
            cursors.Add(cursorPosition);
        }

        await Clients.OthersInGroup("IDE").SendAsync("CursorMoved", cursorPosition);
    }

    public async Task SendFileContent(string filePath, string content)
    {
        await Clients.OthersInGroup("IDE").SendAsync("FileChanged", filePath, content);
    }

    public async Task SendTextChange(string filePath, int from, int to, string insertedText)
    {
        Console.WriteLine($"Получено изменение текста: файл={filePath}, from={from}, to={to}, text='{insertedText}'");
        
        await Clients.OthersInGroup("IDE").SendAsync("TextChanged", filePath, from, to, insertedText);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (ConnectedUsers.TryGetValue(Context.ConnectionId, out var user))
        {
            await Clients.Group("IDE").SendAsync("UserLeft", user.Id);
            ConnectedUsers.TryRemove(Context.ConnectionId, out _);
            UserCursors.TryRemove(Context.ConnectionId, out _);
        }

        await base.OnDisconnectedAsync(exception);
    }
}

public class User
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string? Avatar { get; set; }
}

public class CursorPosition
{
    public string UserId { get; set; } = string.Empty;
    public int Line { get; set; }
    public int Column { get; set; }
    public string File { get; set; } = string.Empty;
}
