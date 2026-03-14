using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Application.UseCases.Queries;
using System.Security.Claims;

namespace ProjectService.API.Controllers;

[ApiController]
[Route("api/v1/projects/invites")]
[Authorize]
public class ProjectInvitesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProjectInvitesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("project/{projectId}")]
    public async Task<IActionResult> InviteMember(
        Guid projectId,
        [FromBody] InviteMemberRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }


        var command = new InviteMemberCommand(
            projectId,
            request.InviteeId,
            userId.Value
        );

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(InviteMember),
            new { projectId },
            result);
    }

    [HttpPost("accept")]
    public async Task<IActionResult> AcceptInvite(
        [FromBody] AcceptInviteRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new AcceptInviteCommand(
            request.Token,
            userId.Value
        );

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpGet("incoming")]
    public async Task<IActionResult> GetIncomingInvites(
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }


        var query = new GetIncomingInvitesQuery(userId.Value, null);
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("outgoing")]
    public async Task<IActionResult> GetOutgoingInvites(
        [FromQuery] Guid? projectId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var query = new GetOutgoingInvitesQuery(userId.Value, projectId);
        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpPost("{inviteId}/decline")]
    public async Task<IActionResult> DeclineInvite(
        Guid inviteId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new DeclineInviteCommand(inviteId, userId.Value);
        await _mediator.Send(command, cancellationToken);

        return NoContent();
    }

    [HttpDelete("{inviteId}")]
    public async Task<IActionResult> CancelInvite(
        Guid inviteId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new CancelInviteCommand(inviteId, userId.Value);
        await _mediator.Send(command, cancellationToken);

        return NoContent();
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

    private string? GetUserEmail()
    {

        var emailClaim = User.FindFirst(ClaimTypes.Email)?.Value 
            ?? User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value
            ?? User.FindFirst("email")?.Value;
        return emailClaim;
    }
}

public record InviteMemberRequest(Guid InviteeId);
public record AcceptInviteRequest(string Token);

