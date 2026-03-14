using FileService.Core.Abstractions;
using FileService.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FileService.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId}/files/{fileId}/history")]
[Authorize]
public class FileHistoryController : ControllerBase
{
    private readonly IFileChangeHistoryRepository _historyRepository;
    private readonly ILogger<FileHistoryController> _logger;

    public FileHistoryController(
        IFileChangeHistoryRepository historyRepository,
        ILogger<FileHistoryController> logger)
    {
        _historyRepository = historyRepository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetFileHistory(
        Guid projectId,
        Guid fileId,
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var history = await _historyRepository.GetByFileIdAsync(fileId, take, cancellationToken);
        
        var result = history.Select(h => new FileHistoryDto
        {
            Id = h.Id.ToString(),
            FileId = h.FileId.ToString(),
            UserId = h.UserId.ToString(),
            UserName = h.UserName,
            Patch = h.Patch,
            PreviousContent = h.PreviousContent,
            StartLine = h.StartLine,
            EndLine = h.EndLine,
            ChangeType = h.ChangeType,
            Timestamp = h.Timestamp.ToString("o")
        });

        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> RecordChange(
        Guid projectId,
        Guid fileId,
        [FromBody] RecordChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var userName = User.FindFirst(ClaimTypes.Name)?.Value 
            ?? User.FindFirst("name")?.Value 
            ?? "Unknown";

        var history = new FileChangeHistory
        {
            Id = Guid.NewGuid(),
            FileId = fileId,
            ProjectId = projectId,
            UserId = userId.Value,
            UserName = userName,
            Patch = request.Patch,
            PreviousContent = request.PreviousContent,
            StartLine = request.StartLine,
            EndLine = request.EndLine,
            ChangeType = request.ChangeType ?? "Modify",
            Timestamp = DateTime.UtcNow
        };

        await _historyRepository.AddAsync(history, cancellationToken);

        _logger.LogInformation("Recorded change for file {FileId} by user {UserId}", fileId, userId);

        return Ok(new FileHistoryDto
        {
            Id = history.Id.ToString(),
            FileId = history.FileId.ToString(),
            UserId = history.UserId.ToString(),
            UserName = history.UserName,
            Patch = history.Patch,
            PreviousContent = history.PreviousContent,
            StartLine = history.StartLine,
            EndLine = history.EndLine,
            ChangeType = history.ChangeType,
            Timestamp = history.Timestamp.ToString("o")
        });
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

public class FileHistoryDto
{
    public string Id { get; set; } = string.Empty;
    public string FileId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Patch { get; set; } = string.Empty;
    public string? PreviousContent { get; set; }
    public int StartLine { get; set; }
    public int EndLine { get; set; }
    public string ChangeType { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
}

public class RecordChangeRequest
{
    public string Patch { get; set; } = string.Empty;
    public string? PreviousContent { get; set; }
    public int StartLine { get; set; }
    public int EndLine { get; set; }
    public string? ChangeType { get; set; }
}
