using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Application.UseCases.Queries;
using System.Security.Claims;

namespace ProjectService.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId}/members")]
[Authorize]
public class ProjectMembersController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProjectMembersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> AddMember(
        Guid projectId,
        [FromBody] AddProjectMemberRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }


        var inviteCommand = new InviteMemberCommand(
            projectId,
            request.UserId, 
            userId.Value
        );

        var result = await _mediator.Send(inviteCommand, cancellationToken);

        return CreatedAtAction(
            nameof(GetMembers),
            new { projectId },
            result);
    }

    [HttpGet]
    public async Task<IActionResult> GetMembers(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var query = new GetProjectMembersQuery(projectId, userId);

        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> RemoveMember(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var currentUserId = GetUserId();
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        var command = new RemoveProjectMemberCommand(
            projectId,
            userId,
            currentUserId.Value
        );

        await _mediator.Send(command, cancellationToken);

        return NoContent();
    }

    [HttpPost("leave")]
    public async Task<IActionResult> LeaveProject(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var currentUserId = GetUserId();
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        var command = new LeaveProjectCommand(
            projectId,
            currentUserId.Value
        );

        await _mediator.Send(command, cancellationToken);

        return NoContent();
    }

    [HttpPatch("{userId}/role")]
    public async Task<IActionResult> UpdateRole(
        Guid projectId,
        Guid userId,
        [FromBody] UpdateMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var currentUserId = GetUserId();
        if (currentUserId == null)
        {
            return Unauthorized();
        }

        var command = new UpdateMemberRoleCommand(
            projectId,
            userId,
            request.NewRole,
            currentUserId.Value
        );

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    private Guid? GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            return userId;
        }
        return null;
    }
}

public record AddProjectMemberRequest(Guid UserId, string Role);
public record UpdateMemberRoleRequest(string NewRole);

