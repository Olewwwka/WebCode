using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace RunnerService.API.SignalR;

[Authorize]
public class ExecutionHub : Hub
{
    public async Task JoinExecutionGroup(Guid jobId)
    {
        var groupName = $"execution:{jobId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
    }

    public async Task LeaveExecutionGroup(Guid jobId)
    {
        var groupName = $"execution:{jobId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
    }
}

