using Microsoft.AspNetCore.SignalR;
using ProjectService.Core.Abstractions.Services;

namespace ProjectService.API.SignalR;

public class ProjectHub : Hub
{
    private readonly IPermissionService _permissionService;

    public ProjectHub(IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    public async Task JoinProject(Guid projectId)
    {
        var userIdClaim = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("User is not authenticated");
        }


        var canView = await _permissionService.CanViewProjectAsync(projectId, userId);
        if (!canView)
        {
            throw new UnauthorizedAccessException($"User {userId} does not have permission to view project {projectId}");
        }


        var groupName = $"project:{projectId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        await Clients.Group(groupName).SendAsync("UserJoinedProject", new { ProjectId = projectId, UserId = userId });
    }

    public async Task LeaveProject(Guid projectId)
    {
        var userIdClaim = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            var groupName = $"project:{projectId}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

            await Clients.Group(groupName).SendAsync("UserLeftProject", new { ProjectId = projectId, UserId = userId });
        }
    }
}
