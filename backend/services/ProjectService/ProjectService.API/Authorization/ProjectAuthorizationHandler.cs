using Microsoft.AspNetCore.Authorization;
using ProjectService.Core.Abstractions.Services;
using System.Security.Claims;

namespace ProjectService.API.Authorization;

public class ProjectAuthorizationRequirement : IAuthorizationRequirement
{
    public string RequiredPermission { get; }

    public ProjectAuthorizationRequirement(string requiredPermission)
    {
        RequiredPermission = requiredPermission;
    }
}

public class ProjectAuthorizationHandler : AuthorizationHandler<ProjectAuthorizationRequirement, Guid>
{
    private readonly IPermissionService _permissionService;

    public ProjectAuthorizationHandler(IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ProjectAuthorizationRequirement requirement,
        Guid projectId)
    {
        
        if (context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
            return;
        }

        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return;
        }

        var hasPermission = requirement.RequiredPermission switch
        {
            "Owner" => await _permissionService.IsOwnerAsync(projectId, userId),
            "Admin" => await _permissionService.CanManageProjectAsync(projectId, userId),
            "Member" => await _permissionService.CanViewProjectAsync(projectId, userId),
            "Viewer" => await _permissionService.CanViewProjectAsync(projectId, userId),
            _ => false
        };

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}

