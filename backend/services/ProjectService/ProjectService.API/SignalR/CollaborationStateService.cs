using System.Collections.Concurrent;
using System.Linq;
using ProjectService.API.Contracts;

namespace ProjectService.API.SignalR;

public interface ICollaborationStateService
{
    Task SetProjectPresenceAsync(Guid projectId, ParticipantDto participant, string connectionId);
    Task RemoveProjectPresenceAsync(Guid projectId, Guid userId, string connectionId);
    Task<FileCollaborationState> OpenFileAsync(Guid projectId, Guid fileId, ParticipantDto participant);
    Task<FileCollaborationState?> CloseFileAsync(Guid projectId, Guid fileId, Guid userId);
    Task<FileCollaborationState?> UpdateCursorAsync(Guid projectId, Guid fileId, CursorDto cursor);
    Task<(bool locked, FileCollaborationState? state)> TryLockAsync(Guid projectId, Guid fileId, LineLockDto lockDto);
    Task<FileCollaborationState?> UnlockAsync(Guid projectId, Guid fileId, Guid userId, int startLine, int endLine);
    Task<FileCollaborationState?> AppendChangeAsync(Guid projectId, Guid fileId, ChangeRecordDto change, int historyLimit = 200);
    IReadOnlyCollection<ParticipantDto> GetProjectParticipants(Guid projectId);
    FileCollaborationState? GetFileState(Guid fileId);
    IEnumerable<FilePresenceDto> GetProjectFilePresences(Guid projectId);
    Task<(bool success, FileLockDto? lockInfo)> TryAcquireEditLockAsync(Guid projectId, Guid fileId, Guid userId, string userName);
    Task<bool> ReleaseEditLockAsync(Guid projectId, Guid fileId, Guid userId);
    FileLockDto? GetEditLock(Guid fileId);
    bool IsFileLockedByOther(Guid fileId, Guid userId);
}

public class CollaborationStateService : ICollaborationStateService
{
    private const int DefaultHistoryLimit = 200;
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, ParticipantDto>> _projectParticipants = new();
    private readonly ConcurrentDictionary<Guid, FileCollaborationState> _files = new();
    private readonly ConcurrentDictionary<string, Guid> _connectionToUser = new();
    private readonly ConcurrentDictionary<Guid, ConcurrentBag<Guid>> _projectFiles = new();

    public Task SetProjectPresenceAsync(Guid projectId, ParticipantDto participant, string connectionId)
    {
        var dict = _projectParticipants.GetOrAdd(projectId, _ => new ConcurrentDictionary<Guid, ParticipantDto>());
        dict[participant.UserId] = participant;
        _connectionToUser[connectionId] = participant.UserId;
        return Task.CompletedTask;
    }

    public Task RemoveProjectPresenceAsync(Guid projectId, Guid userId, string connectionId)
    {
        if (_projectParticipants.TryGetValue(projectId, out var dict))
        {
            dict.TryRemove(userId, out _);
            if (dict.IsEmpty)
            {
                _projectParticipants.TryRemove(projectId, out _);
            }
        }

        _connectionToUser.TryRemove(connectionId, out _);
        return Task.CompletedTask;
    }

    public Task<FileCollaborationState> OpenFileAsync(Guid projectId, Guid fileId, ParticipantDto participant)
    {
        var dict = _projectParticipants.GetOrAdd(projectId, _ => new ConcurrentDictionary<Guid, ParticipantDto>());
        dict[participant.UserId] = participant;

        var state = _files.GetOrAdd(fileId, _ => new FileCollaborationState { ProjectId = projectId });
        state.Participants[participant.UserId] = participant;
        var files = _projectFiles.GetOrAdd(projectId, _ => new ConcurrentBag<Guid>());
        files.Add(fileId);
        return Task.FromResult(state);
    }

    public Task<FileCollaborationState?> CloseFileAsync(Guid projectId, Guid fileId, Guid userId)
    {
        if (_files.TryGetValue(fileId, out var state))
        {
            state.Participants.TryRemove(userId, out _);
            state.Cursors.TryRemove(userId, out _);
            state.Locks.RemoveAll(l => l.UserId == userId);
            
            if (state.EditLock?.UserId == userId)
            {
                state.EditLock = null;
            }
            
            if (state.Participants.IsEmpty)
            {
                _files.TryRemove(fileId, out _);
            }
            return Task.FromResult<FileCollaborationState?>(state);
        }

        return Task.FromResult<FileCollaborationState?>(null);
    }

    public Task<FileCollaborationState?> UpdateCursorAsync(Guid projectId, Guid fileId, CursorDto cursor)
    {
        if (_files.TryGetValue(fileId, out var state))
        {
            state.Cursors[cursor.UserId] = cursor;
            return Task.FromResult<FileCollaborationState?>(state);
        }
        return Task.FromResult<FileCollaborationState?>(null);
    }

    public Task<(bool locked, FileCollaborationState? state)> TryLockAsync(Guid projectId, Guid fileId, LineLockDto lockDto)
    {
        var state = _files.GetOrAdd(fileId, _ => new FileCollaborationState());

        bool overlaps = state.Locks.Any(l =>
            l.UserId != lockDto.UserId &&
            RangesOverlap(l.StartLine, l.EndLine, lockDto.StartLine, lockDto.EndLine));

        if (overlaps)
        {
            return Task.FromResult<(bool, FileCollaborationState?)>((false, state));
        }

        state.Locks.RemoveAll(l => l.UserId == lockDto.UserId && l.StartLine == lockDto.StartLine && l.EndLine == lockDto.EndLine);
        state.Locks.Add(lockDto);
        return Task.FromResult<(bool, FileCollaborationState?)>((true, state));
    }

    public Task<FileCollaborationState?> UnlockAsync(Guid projectId, Guid fileId, Guid userId, int startLine, int endLine)
    {
        if (_files.TryGetValue(fileId, out var state))
        {
            state.Locks.RemoveAll(l => l.UserId == userId && l.StartLine == startLine && l.EndLine == endLine);
            return Task.FromResult<FileCollaborationState?>(state);
        }
        return Task.FromResult<FileCollaborationState?>(null);
    }

    public Task<FileCollaborationState?> AppendChangeAsync(Guid projectId, Guid fileId, ChangeRecordDto change, int historyLimit = DefaultHistoryLimit)
    {
        var state = _files.GetOrAdd(fileId, _ => new FileCollaborationState());
        state.History.AddLast(change);
        while (state.History.Count > historyLimit)
        {
            state.History.RemoveFirst();
        }
        return Task.FromResult<FileCollaborationState?>(state);
    }

    public IReadOnlyCollection<ParticipantDto> GetProjectParticipants(Guid projectId)
    {
        if (_projectParticipants.TryGetValue(projectId, out var dict))
        {
            return dict.Values.ToList();
        }
        return Array.Empty<ParticipantDto>();
    }

    public FileCollaborationState? GetFileState(Guid fileId)
    {
        _files.TryGetValue(fileId, out var state);
        return state;
    }

    public IEnumerable<FilePresenceDto> GetProjectFilePresences(Guid projectId)
    {
        if (_projectFiles.TryGetValue(projectId, out var files))
        {
            foreach (var fileId in files.Distinct())
            {
                if (_files.TryGetValue(fileId, out var state) && state.Participants.Any())
                {
                    yield return new FilePresenceDto(fileId, state.Participants.Values.ToList());
                }
            }
        }
    }

    public Task<(bool success, FileLockDto? lockInfo)> TryAcquireEditLockAsync(Guid projectId, Guid fileId, Guid userId, string userName)
    {
        var state = _files.GetOrAdd(fileId, _ => new FileCollaborationState { ProjectId = projectId });

        if (state.EditLock != null && state.EditLock.UserId != userId)
        {
            return Task.FromResult<(bool, FileLockDto?)>((false, state.EditLock));
        }

        var lockInfo = new FileLockDto(fileId, userId, userName, DateTime.UtcNow);
        state.EditLock = lockInfo;
        return Task.FromResult<(bool, FileLockDto?)>((true, lockInfo));
    }

    public Task<bool> ReleaseEditLockAsync(Guid projectId, Guid fileId, Guid userId)
    {
        if (_files.TryGetValue(fileId, out var state))
        {
            if (state.EditLock?.UserId == userId)
            {
                state.EditLock = null;
                return Task.FromResult(true);
            }
        }
        return Task.FromResult(false);
    }

    public FileLockDto? GetEditLock(Guid fileId)
    {
        if (_files.TryGetValue(fileId, out var state))
        {
            return state.EditLock;
        }
        return null;
    }

    public bool IsFileLockedByOther(Guid fileId, Guid userId)
    {
        if (_files.TryGetValue(fileId, out var state))
        {
            return state.EditLock != null && state.EditLock.UserId != userId;
        }
        return false;
    }

    private static bool RangesOverlap(int aStart, int aEnd, int bStart, int bEnd)
    {
        return aStart <= bEnd && bStart <= aEnd;
    }
}
