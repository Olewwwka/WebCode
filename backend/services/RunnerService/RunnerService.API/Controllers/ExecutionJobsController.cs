using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RunnerService.Application.DTO;
using RunnerService.Application.UseCases.Commands;
using RunnerService.Application.UseCases.Queries;
using System.Security.Claims;

namespace RunnerService.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId}/executions")]
[Authorize]
public class ExecutionJobsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ExecutionJobsController> _logger;

    public ExecutionJobsController(IMediator mediator, ILogger<ExecutionJobsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateExecutionJob(
        Guid projectId,
        [FromBody] CreateExecutionJobRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new CreateExecutionJobCommand
        {
            ProjectId = projectId,
            UserId = userId.Value,
            Language = request.Language,
            Code = request.Code,
            UseProjectFiles = request.UseProjectFiles,
            EntryPoint = request.EntryPoint,
            Input = request.Input,
            TimeoutSeconds = request.TimeoutSeconds,
            ResourceLimits = request.ResourceLimits
        };

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{jobId}")]
    public async Task<IActionResult> GetExecutionJob(
        Guid projectId,
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var query = new GetExecutionJobQuery { JobId = jobId };
        var result = await _mediator.Send(query, cancellationToken);

        if (result == null)
        {
            return NotFound();
        }

        if (result.ProjectId != projectId)
        {
            return Forbid();
        }

        return Ok(result);
    }

    private Guid? GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (Guid.TryParse(userIdClaim, out var userId))
        {
            return userId;
        }

        return null;
    }
}

