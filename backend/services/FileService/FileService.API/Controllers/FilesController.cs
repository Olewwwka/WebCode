using FileService.Application.Contracts.Requests;
using FileService.Application.UseCases.Commands;
using FileService.Application.UseCases.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.Extensions.Logging;

namespace FileService.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId}/files")]
[Authorize]
public class FilesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<FilesController> _logger;

    public FilesController(IMediator mediator, ILogger<FilesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost("upload-url")]
    public async Task<IActionResult> GenerateUploadUrl(
        Guid projectId,
        [FromBody] GenerateUploadUrlRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new GenerateUploadUrlCommand(
            projectId,
            userId.Value,
            request.FileName,
            request.FilePath,
            request.FileSize,
            request.FileType,
            request.ContentType,
            request.Overwrite
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("bootstrap")]
    [AllowAnonymous]
    public async Task<IActionResult> CreateInitialProjectFiles(
        Guid projectId,
        [FromBody] CreateInitialProjectFilesRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateInitialProjectFilesCommand(
            projectId,
            request.OwnerId,
            request.Language);

        await _mediator.Send(command, cancellationToken);
        return Ok();
    }

    [HttpPost("{fileId}/complete")]
    public async Task<IActionResult> CompleteFileUpload(
        Guid projectId,
        Guid fileId,
        [FromBody] CompleteFileUploadRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new CompleteFileUploadCommand(
            projectId,
            fileId,
            userId.Value,
            request.MinIOObjectName,
            request.FileSize,
            request.FileType,
            request.Overwrite
        );

        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{fileId}/download-url")]
    public async Task<IActionResult> GetFileDownloadUrl(
        Guid projectId,
        Guid fileId,
        [FromQuery] int expiresIn = 60,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var query = new GetFileDownloadUrlQuery(projectId, fileId, userId.Value, expiresIn);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{fileId}")]
    public async Task<IActionResult> GetFileMetadata(
        Guid projectId,
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();

        var query = new GetFileMetadataQuery(projectId, fileId, userId);
        var result = await _mediator.Send(query, cancellationToken);

        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetProjectFiles(
        Guid projectId,
        [FromQuery] string? path = null,
        [FromQuery] bool includeDeleted = false,
        [FromQuery] int page = 1,
        [FromQuery] int size = 50,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();

        var query = new GetProjectFilesQuery(projectId, userId, path, includeDeleted, page, size);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("tree")]
    public async Task<IActionResult> GetFileTree(
        Guid projectId,
        [FromQuery] string? rootPath = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();

        var query = new GetFileTreeQuery(projectId, userId, rootPath);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{fileId}")]
    public async Task<IActionResult> DeleteFile(
        Guid projectId,
        Guid fileId,
        [FromQuery] bool permanent = false,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new DeleteFileCommand(projectId, fileId, userId.Value, permanent);
        await _mediator.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{fileId}/rename")]
    public async Task<IActionResult> RenameFile(
        Guid projectId,
        Guid fileId,
        [FromBody] RenameFileRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new RenameFileCommand(projectId, fileId, userId.Value, request.NewFileName);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{fileId}/move")]
    public async Task<IActionResult> MoveFile(
        Guid projectId,
        Guid fileId,
        [FromBody] MoveFileRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var command = new MoveFileCommand(projectId, fileId, userId.Value, request.NewPath);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    private Guid? GetUserId()
    {

        if (!User.Identity?.IsAuthenticated ?? true)
        {
            _logger.LogWarning("User is not authenticated. Identity: {Identity}, Claims count: {ClaimsCount}", 
                User.Identity?.Name, User.Claims.Count());
            return null;
        }


        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;

        _logger.LogInformation("Extracting userId. ClaimTypes.NameIdentifier: {NameId}, sub: {Sub}, All claims: {Claims}",
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            User.FindFirst("sub")?.Value,
            string.Join(", ", User.Claims.Select(c => $"{c.Type}={c.Value}")));

        if (string.IsNullOrEmpty(userIdClaim))
        {
            _logger.LogWarning("UserId claim not found. Available claims: {Claims}",
                string.Join(", ", User.Claims.Select(c => $"{c.Type}={c.Value}")));
            return null;
        }

        if (Guid.TryParse(userIdClaim, out var userId))
        {
            _logger.LogInformation("Successfully extracted userId: {UserId}", userId);
            return userId;
        }

        _logger.LogWarning("Failed to parse userId from claim value: {ClaimValue}", userIdClaim);
        return null;
    }
}
