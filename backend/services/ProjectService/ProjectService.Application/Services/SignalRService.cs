using Microsoft.AspNetCore.SignalR;
using ProjectService.API.SignalR;
using Shared.Contracts.Events;

namespace ProjectService.Application.Services;

public class SignalRService : ISignalRService
{
    private readonly IHubContext<ProjectHub> _hubContext;

    public SignalRService(IHubContext<ProjectHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendProjectUpdatedAsync(ProjectUpdatedEvent @event)
    {
        var groupName = $"project:{@event.ProjectId}";
        await _hubContext.Clients.Group(groupName).SendAsync("ProjectUpdated", @event);
    }

    public async Task SendMemberAddedAsync(ProjectMemberAddedEvent @event)
    {
        var groupName = $"project:{@event.ProjectId}";
        await _hubContext.Clients.Group(groupName).SendAsync("MemberAdded", @event);
    }

    public async Task SendMemberRemovedAsync(ProjectMemberRemovedEvent @event)
    {
        var groupName = $"project:{@event.ProjectId}";
        await _hubContext.Clients.Group(groupName).SendAsync("MemberRemoved", @event);
    }

    public async Task SendMemberRoleChangedAsync(ProjectMemberRoleChangedEvent @event)
    {
        var groupName = $"project:{@event.ProjectId}";
        await _hubContext.Clients.Group(groupName).SendAsync("MemberRoleChanged", @event);
    }

    public async Task SendInviteStatusChangedAsync(Guid projectId, Guid inviteId, int status)
    {
        var groupName = $"project:{projectId}";
        await _hubContext.Clients.Group(groupName).SendAsync("InviteStatusChanged", new { InviteId = inviteId, Status = status, ProjectId = projectId });
    }
}

