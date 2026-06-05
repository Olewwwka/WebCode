using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectService.Application.Contracts.Requests;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Application.UseCases.Queries;
using System.Security.Claims;

namespace ProjectService.API.Controllers;

[ApiController]
[Route("api/v1/admin/projects")]
[Authorize(Policy = "AdminPolicy")]
public class AdminProjectsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AdminProjectsController> _logger;

    public AdminProjectsController(IMediator mediator, ILogger<AdminProjectsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllProjects(
        [FromQuery] string? search,
        [FromQuery] bool includeDeleted = false,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetAllProjectsAdminQuery(search, includeDeleted, page, size);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }
    [HttpDelete("{projectId}")]
    public async Task<IActionResult> DeleteProject(Guid projectId, CancellationToken cancellationToken)
    {
        _logger.LogWarning("Admin deleting project {ProjectId}", projectId);

        var command = new AdminDeleteProjectCommand(projectId);
        await _mediator.Send(command, cancellationToken);

        return NoContent();
    }

    [HttpPatch("{projectId}")]
    public async Task<IActionResult> UpdateProject(
        Guid projectId,
        [FromBody] UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var adminId = GetUserId();
        if (adminId == null)
        {
            return Unauthorized();
        }

        var command = new UpdateProjectCommand(
            projectId,
            adminId.Value,
            request.Name,
            request.Description,
            request.Language,
            request.IsPublic
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{projectId}/restore")]
    public async Task<IActionResult> RestoreProject(Guid projectId, CancellationToken cancellationToken)
    {
        var adminId = GetUserId();
        if (adminId == null)
        {
            return Unauthorized();
        }

        var command = new AdminRestoreProjectCommand(projectId, adminId.Value);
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
}
