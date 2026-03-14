using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectService.Application.UseCases.Queries;
using System.Security.Claims;

namespace ProjectService.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId}/history")]
[Authorize]
public class ProjectHistoryController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProjectHistoryController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetHistory(
        Guid projectId,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var query = new GetProjectHistoryQuery(projectId, userId, Math.Min(limit, 100));

        var result = await _mediator.Send(query, cancellationToken);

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

