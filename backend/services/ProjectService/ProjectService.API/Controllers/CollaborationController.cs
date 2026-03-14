using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectService.API.Contracts;
using ProjectService.API.SignalR;
using ProjectService.Core.Abstractions.Services;
using System.Linq;

namespace ProjectService.API.Controllers;

[ApiController]
[Route("api/collaboration")]
[Authorize]
public class CollaborationController : ControllerBase
{
    private readonly ICollaborationStateService _stateService;
    private readonly IPermissionService _permissionService;

    public CollaborationController(ICollaborationStateService stateService, IPermissionService permissionService)
    {
        _stateService = stateService;
        _permissionService = permissionService;
    }

    [HttpGet("projects/{projectId:guid}/files/{fileId:guid}/history")]
    public async Task<ActionResult<IEnumerable<ChangeRecordDto>>> GetFileHistory(Guid projectId, Guid fileId, [FromQuery] int take = 50)
    {
        var userIdClaim = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var canView = await _permissionService.CanViewProjectAsync(projectId, userId);
        if (!canView)
        {
            return Forbid();
        }

        var state = _stateService.GetFileState(fileId);
        if (state == null)
        {
            return Ok(Array.Empty<ChangeRecordDto>());
        }

        var changes = state.History.Reverse().Take(Math.Max(1, Math.Min(take, 200))).ToList();
        return Ok(changes);
    }

    [HttpGet("projects/{projectId:guid}/presence")]
    public async Task<ActionResult<IEnumerable<FilePresenceDto>>> GetProjectPresence(Guid projectId)
    {
        var userIdClaim = User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var canView = await _permissionService.CanViewProjectAsync(projectId, userId);
        if (!canView)
        {
            return Forbid();
        }

        var result = _stateService.GetProjectFilePresences(projectId).ToList();
        return Ok(result);
    }
}


