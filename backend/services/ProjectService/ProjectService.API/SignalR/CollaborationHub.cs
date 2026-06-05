using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ProjectService.API.Contracts;
using ProjectService.API.Services;
using ProjectService.Core.Abstractions.Services;
using System.Linq;

namespace ProjectService.API.SignalR;

[Authorize]
public class CollaborationHub : Hub
{
    private readonly IPermissionService _permissionService;
    private readonly ICollaborationStateService _state;
    private readonly IFileHistoryService _fileHistoryService;

    public CollaborationHub(
        IPermissionService permissionService, 
        ICollaborationStateService state,
        IFileHistoryService fileHistoryService)
    {
        _permissionService = permissionService;
        _state = state;
        _fileHistoryService = fileHistoryService;
    }

    private static string ProjectGroup(Guid projectId) => $"project:{projectId}";
    private static string FileGroup(Guid projectId, Guid fileId) => $"project:{projectId}:file:{fileId}";

    public async Task JoinProject(Guid projectId, ParticipantDto participant)
    {
        await EnsureCanView(projectId);
        await _state.SetProjectPresenceAsync(projectId, participant, Context.ConnectionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, ProjectGroup(projectId));

        await Clients.Group(ProjectGroup(projectId))
            .SendAsync("PresenceChanged", new { ProjectId = projectId, Participants = _state.GetProjectParticipants(projectId) });
    }

    public async Task LeaveProject(Guid projectId)
    {
        var userId = GetUserId();
        await _state.RemoveProjectPresenceAsync(projectId, userId, Context.ConnectionId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ProjectGroup(projectId));

        await Clients.Group(ProjectGroup(projectId))
            .SendAsync("PresenceChanged", new { ProjectId = projectId, Participants = _state.GetProjectParticipants(projectId) });
    }

    public async Task OpenFile(Guid projectId, Guid fileId, ParticipantDto participant)
    {
        await EnsureCanView(projectId);
        await Groups.AddToGroupAsync(Context.ConnectionId, FileGroup(projectId, fileId));

        var state = await _state.OpenFileAsync(projectId, fileId, participant);

        await Clients.Group(FileGroup(projectId, fileId))
            .SendAsync("FilePresenceUpdated", new FilePresenceDto(fileId, state.Participants.Values.ToList()));
        await Clients.Group(ProjectGroup(projectId))
            .SendAsync("FilePresenceUpdated", new FilePresenceDto(fileId, state.Participants.Values.ToList()));

        await Clients.Caller.SendAsync("FileState", new
        {
            FileId = fileId,
            Participants = state.Participants.Values.ToList(),
            Cursors = state.Cursors.Values.ToList(),
            Locks = state.Locks.ToList(),
            History = state.History.ToList(),
            EditLock = state.EditLock
        });
    }

    public async Task CloseFile(Guid projectId, Guid fileId)
    {
        var userId = GetUserId();
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, FileGroup(projectId, fileId));
        var state = await _state.CloseFileAsync(projectId, fileId, userId);
        if (state != null)
        {
            await Clients.Group(FileGroup(projectId, fileId))
                .SendAsync("FilePresenceUpdated", new FilePresenceDto(fileId, state.Participants.Values.ToList()));
            await Clients.Group(ProjectGroup(projectId))
                .SendAsync("FilePresenceUpdated", new FilePresenceDto(fileId, state.Participants.Values.ToList()));
        }
    }

    public async Task UpdateCursor(Guid projectId, Guid fileId, CursorDto cursor)
    {
        await EnsureCanView(projectId);
        var state = await _state.UpdateCursorAsync(projectId, fileId, cursor);
        if (state != null)
        {
            await Clients.Group(FileGroup(projectId, fileId))
                .SendAsync("CursorUpdated", cursor);
        }
    }

    public async Task LockLines(Guid projectId, Guid fileId, LineLockDto lockDto)
    {
        await EnsureCanView(projectId);
        var (locked, state) = await _state.TryLockAsync(projectId, fileId, lockDto);
        if (!locked)
        {
            await Clients.Caller.SendAsync("LockRejected", lockDto);
            return;
        }

        await Clients.Group(FileGroup(projectId, fileId))
            .SendAsync("LinesLocked", lockDto);
    }

    public async Task UnlockLines(Guid projectId, Guid fileId, int startLine, int endLine)
    {
        await EnsureCanView(projectId);
        var userId = GetUserId();
        var state = await _state.UnlockAsync(projectId, fileId, userId, startLine, endLine);
        if (state != null)
        {
            await Clients.Group(FileGroup(projectId, fileId))
                .SendAsync("LinesUnlocked", new { FileId = fileId, UserId = userId, StartLine = startLine, EndLine = endLine });
        }
    }

    public async Task SendChange(Guid projectId, Guid fileId, string patch, string? previousContent, int startLine, int endLine)
    {
        await EnsureCanEdit(projectId);
        var userId = GetUserId();
        
        if (_state.IsFileLockedByOther(fileId, userId))
        {
            await Clients.Caller.SendAsync("EditBlocked", new { FileId = fileId, Message = "File is being edited by another user" });
            return;
        }
        
        var change = new ChangeRecordDto(Guid.NewGuid(), userId, fileId, DateTime.UtcNow, patch, previousContent, startLine, endLine);
        var state = await _state.AppendChangeAsync(projectId, fileId, change);
        if (state != null)
        {
            await Clients.Group(FileGroup(projectId, fileId))
                .SendAsync("ChangeApplied", change);
        }
    }

    public async Task AcquireEditLock(Guid projectId, Guid fileId)
    {
        await EnsureCanEdit(projectId);
        var userId = GetUserId();
        var userName = GetUserName();
        
        var (success, lockInfo) = await _state.TryAcquireEditLockAsync(projectId, fileId, userId, userName);
        
        if (success)
        {
            await Clients.Group(FileGroup(projectId, fileId))
                .SendAsync("FileLockAcquired", lockInfo);
            await Clients.Group(ProjectGroup(projectId))
                .SendAsync("FileLockAcquired", lockInfo);
        }
        else
        {
            await Clients.Caller.SendAsync("FileLockRejected", new { FileId = fileId, LockedBy = lockInfo });
        }
    }

    public async Task ReleaseEditLock(Guid projectId, Guid fileId)
    {
        var userId = GetUserId();
        var released = await _state.ReleaseEditLockAsync(projectId, fileId, userId);
        
        if (released)
        {
            await Clients.Group(FileGroup(projectId, fileId))
                .SendAsync("FileLockReleased", new { FileId = fileId, UserId = userId });
            await Clients.Group(ProjectGroup(projectId))
                .SendAsync("FileLockReleased", new { FileId = fileId, UserId = userId });
        }
    }

    public async Task SaveFile(Guid projectId, Guid fileId, string content, string? previousContent)
    {
        await EnsureCanEdit(projectId);
        var userId = GetUserId();
        var userName = GetUserName();
        
        if (_state.IsFileLockedByOther(fileId, userId))
        {
            await Clients.Caller.SendAsync("SaveBlocked", new { FileId = fileId, Message = "File is locked by another user" });
            return;
        }
        
        var token = GetAccessToken();
        await _fileHistoryService.RecordChangeAsync(projectId, fileId, userId, userName, content, previousContent, 1, content.Split('\n').Length, token);
        
        var released = await _state.ReleaseEditLockAsync(projectId, fileId, userId);
        if (released)
        {
            await Clients.Group(FileGroup(projectId, fileId))
                .SendAsync("FileLockReleased", new { FileId = fileId, UserId = userId });
            await Clients.Group(ProjectGroup(projectId))
                .SendAsync("FileLockReleased", new { FileId = fileId, UserId = userId });
        }

        await Clients.Caller.SendAsync("FileSaved", new { FileId = fileId, Timestamp = DateTime.UtcNow });
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }

    private Guid GetUserId()
    {
        var userIdClaim = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("User is not authenticated");
        }
        return userId;
    }

    private string GetUserName()
    {
        return Context.User?.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
            ?? Context.User?.FindFirst("name")?.Value
            ?? "Unknown";
    }

    private string? GetAccessToken()
    {
        var httpContext = Context.GetHttpContext();
        var authHeader = httpContext?.Request.Headers["Authorization"].FirstOrDefault();
        if (authHeader != null && authHeader.StartsWith("Bearer "))
        {
            return authHeader.Substring(7);
        }
        return httpContext?.Request.Query["access_token"];
    }

    private async Task EnsureCanView(Guid projectId)
    {
        var userId = GetUserId();
        var canView = await _permissionService.CanViewProjectAsync(projectId, userId);
        if (!canView)
        {
            throw new UnauthorizedAccessException($"User {userId} does not have permission to view project {projectId}");
        }
    }

    private async Task EnsureCanEdit(Guid projectId)
    {
        var userId = GetUserId();
        var canEdit = await _permissionService.CanEditFilesAsync(projectId, userId);
        if (!canEdit)
        {
            throw new UnauthorizedAccessException($"User {userId} does not have permission to edit project {projectId}");
        }
    }
}
