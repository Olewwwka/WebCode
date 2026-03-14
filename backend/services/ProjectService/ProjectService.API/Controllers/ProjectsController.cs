using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectService.Application.Contracts.Requests;
using ProjectService.Application.UseCases.Commands;
using ProjectService.Core.Abstractions.Services;
using ProjectService.Application.DTO;
using ProjectService.Application.UseCases.Queries;
using System.Security.Claims;

namespace ProjectService.API.Controllers;

[ApiController]
[Route("api/v1/projects")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ProjectsController> _logger;
    private readonly IPermissionService _permissionService;

    public ProjectsController(
        IMediator mediator,
        ILogger<ProjectsController> logger,
        IPermissionService permissionService)
    {
        _mediator = mediator;
        _logger = logger;
        _permissionService = permissionService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateProject(
        [FromBody] CreateProjectRequest request,
        CancellationToken cancellationToken)
    {

        if (!ModelState.IsValid)
        {
            _logger.LogWarning("Model validation failed: {Errors}", 
                string.Join(", ", ModelState.SelectMany(x => x.Value?.Errors.Select(e => e.ErrorMessage) ?? Enumerable.Empty<string>())));
            return BadRequest(ModelState);
        }

        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }


        _logger.LogInformation("CreateProject request: Name={Name}, Language={Language}, LanguageType={LanguageType}", 
            request.Name, request.Language, request.Language.GetType().Name);

        var command = new CreateProjectCommand(
            request.Name,
            request.Description,
            request.Language,
            request.IsPublic,
            userId.Value
        );

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetProjectById),
            new { projectId = result.Id },
            result);
    }

    [HttpGet]
    public async Task<IActionResult> GetProjects(
        [FromQuery] Guid? ownerId,
        [FromQuery] Guid? memberId,
        [FromQuery] string? search,
        [FromQuery] bool? isPublic,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken cancellationToken = default)
    {


        var query = new GetProjectsQuery(
            ownerId,  
            memberId,
            search,
            isPublic,
            page,
            size
        );

        var result = await _mediator.Send(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("{projectId}")]
    public async Task<IActionResult> GetProjectById(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var isAdmin = User.IsInRole("Admin");

        var query = new GetProjectByIdQuery(projectId, userId, isAdmin);

        var result = await _mediator.Send(query, cancellationToken);

        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet("{projectId}/permissions/me")]
    public async Task<IActionResult> GetMyPermissions(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var isOwner = await _permissionService.IsOwnerAsync(projectId, userId.Value, cancellationToken);
        var permissions = await _permissionService.GetEffectivePermissionsAsync(projectId, userId.Value, cancellationToken);

        var dto = new ProjectPermissionsDto
        {
            ProjectId = projectId,
            IsOwner = isOwner,
            Permissions = permissions
        };

        return Ok(dto);
    }

    [HttpPatch("{projectId}")]
    public async Task<IActionResult> UpdateProject(
        Guid projectId,
        [FromBody] UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new UpdateProjectCommand(
            projectId,
            userId.Value,
            request.Name,
            request.Description,
            request.Language,
            request.IsPublic
        );

        var result = await _mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{projectId}")]
    public async Task<IActionResult> DeleteProject(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new DeleteProjectCommand(projectId, userId.Value);

        await _mediator.Send(command, cancellationToken);

        return NoContent();
    }

    [HttpPost("{projectId}/notifications")]
    public async Task<IActionResult> SendNotificationToMembers(
        Guid projectId,
        [FromBody] SendNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new SendProjectNotificationCommand(
            projectId,
            userId.Value,
            request.Title,
            request.Message
        );

        await _mediator.Send(command, cancellationToken);

        return Ok(new { message = "Уведомление отправлено участникам проекта" });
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

