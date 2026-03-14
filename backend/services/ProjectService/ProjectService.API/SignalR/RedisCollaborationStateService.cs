using System.Text.Json;
using StackExchange.Redis;
using ProjectService.API.Contracts;

namespace ProjectService.API.SignalR;

public class RedisCollaborationStateService : ICollaborationStateService
{
    private const string ProjectParticipantsKey = "collab:project:{0}:participants";
    private const string FileStateKey = "collab:file:{0}:state";
    private const string ProjectFilesKey = "collab:project:{0}:files";
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(30);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly IDatabase _db;

    public RedisCollaborationStateService(IConnectionMultiplexer multiplexer)
    {
        _db = multiplexer.GetDatabase();
    }

    public async Task SetProjectPresenceAsync(Guid projectId, ParticipantDto participant, string connectionId)
    {
        var key = string.Format(ProjectParticipantsKey, projectId);
        await _db.HashSetAsync(key, participant.UserId.ToString(), JsonSerializer.Serialize(participant, JsonOptions));
        await _db.KeyExpireAsync(key, DefaultTtl);
    }

    public async Task RemoveProjectPresenceAsync(Guid projectId, Guid userId, string connectionId)
    {
        var key = string.Format(ProjectParticipantsKey, projectId);
        await _db.HashDeleteAsync(key, userId.ToString());
        var length = await _db.HashLengthAsync(key);
        if (length == 0)
        {
          await _db.KeyDeleteAsync(key);
        }
    }

    public async Task<FileCollaborationState> OpenFileAsync(Guid projectId, Guid fileId, ParticipantDto participant)
    {
        var state = await GetFileStateInternal(fileId) ?? new FileCollaborationState { ProjectId = projectId };
        state.ProjectId = projectId;
        state.Participants[participant.UserId] = participant;
        await SaveFileState(fileId, state);
        await _db.SetAddAsync(string.Format(ProjectFilesKey, projectId), fileId.ToString());
        return state;
    }

    public async Task<FileCollaborationState?> CloseFileAsync(Guid projectId, Guid fileId, Guid userId)
    {
        var state = await GetFileStateInternal(fileId);
        if (state == null) return null;

        state.Participants.TryRemove(userId, out _);
        state.Cursors.TryRemove(userId, out _);
        state.Locks.RemoveAll(l => l.UserId == userId);
        
        if (state.EditLock?.UserId == userId)
        {
            state.EditLock = null;
        }

        if (state.Participants.Count == 0)
        {
            await _db.KeyDeleteAsync(string.Format(FileStateKey, fileId));
            await _db.SetRemoveAsync(string.Format(ProjectFilesKey, projectId), fileId.ToString());
            return state;
        }

        await SaveFileState(fileId, state);
        return state;
    }

    public async Task<FileCollaborationState?> UpdateCursorAsync(Guid projectId, Guid fileId, CursorDto cursor)
    {
        var state = await GetFileStateInternal(fileId);
        if (state == null) return null;

        state.Cursors[cursor.UserId] = cursor;
        await SaveFileState(fileId, state);
        return state;
    }

    public async Task<(bool locked, FileCollaborationState? state)> TryLockAsync(Guid projectId, Guid fileId, LineLockDto lockDto)
    {
        var state = await GetFileStateInternal(fileId) ?? new FileCollaborationState();
        bool overlaps = state.Locks.Any(l =>
            l.UserId != lockDto.UserId &&
            RangesOverlap(l.StartLine, l.EndLine, lockDto.StartLine, lockDto.EndLine));

        if (overlaps)
        {
            return (false, state);
        }

        state.Locks.RemoveAll(l => l.UserId == lockDto.UserId && l.StartLine == lockDto.StartLine && l.EndLine == lockDto.EndLine);
        state.Locks.Add(lockDto);
        await SaveFileState(fileId, state);
        return (true, state);
    }

    public async Task<FileCollaborationState?> UnlockAsync(Guid projectId, Guid fileId, Guid userId, int startLine, int endLine)
    {
        var state = await GetFileStateInternal(fileId);
        if (state == null) return null;

        state.Locks.RemoveAll(l => l.UserId == userId && l.StartLine == startLine && l.EndLine == endLine);
        await SaveFileState(fileId, state);
        return state;
    }

    public async Task<FileCollaborationState?> AppendChangeAsync(Guid projectId, Guid fileId, ChangeRecordDto change, int historyLimit = 200)
    {
        var state = await GetFileStateInternal(fileId) ?? new FileCollaborationState();
        state.History.AddLast(change);
        while (state.History.Count > historyLimit)
        {
            state.History.RemoveFirst();
        }
        await SaveFileState(fileId, state);
        return state;
    }

    public IReadOnlyCollection<ParticipantDto> GetProjectParticipants(Guid projectId)
    {
        var key = string.Format(ProjectParticipantsKey, projectId);
        var entries = _db.HashGetAll(key);
        if (entries == null || entries.Length == 0) return Array.Empty<ParticipantDto>();
        return entries
            .Select(e => JsonSerializer.Deserialize<ParticipantDto>(e.Value!, JsonOptions))
            .Where(x => x != null)
            .Cast<ParticipantDto>()
            .ToList();
    }

    public FileCollaborationState? GetFileState(Guid fileId)
    {
        var state = GetFileStateInternal(fileId).GetAwaiter().GetResult();
        return state;
    }

    public IEnumerable<FilePresenceDto> GetProjectFilePresences(Guid projectId)
    {
        var fileIds = _db.SetMembers(string.Format(ProjectFilesKey, projectId));
        foreach (var fileIdVal in fileIds)
        {
            if (Guid.TryParse(fileIdVal!, out var fileId))
            {
                var state = GetFileStateInternal(fileId).GetAwaiter().GetResult();
                if (state != null && state.Participants.Any())
                {
                    yield return new FilePresenceDto(fileId, state.Participants.Values.ToList());
                }
            }
        }
    }

    public async Task<(bool success, FileLockDto? lockInfo)> TryAcquireEditLockAsync(Guid projectId, Guid fileId, Guid userId, string userName)
    {
        var state = await GetFileStateInternal(fileId) ?? new FileCollaborationState { ProjectId = projectId };

        if (state.EditLock != null && state.EditLock.UserId != userId)
        {
            return (false, state.EditLock);
        }

        var lockInfo = new FileLockDto(fileId, userId, userName, DateTime.UtcNow);
        state.EditLock = lockInfo;
        await SaveFileState(fileId, state);
        return (true, lockInfo);
    }

    public async Task<bool> ReleaseEditLockAsync(Guid projectId, Guid fileId, Guid userId)
    {
        var state = await GetFileStateInternal(fileId);
        if (state == null) return false;

        if (state.EditLock?.UserId == userId)
        {
            state.EditLock = null;
            await SaveFileState(fileId, state);
            return true;
        }
        return false;
    }

    public FileLockDto? GetEditLock(Guid fileId)
    {
        var state = GetFileStateInternal(fileId).GetAwaiter().GetResult();
        return state?.EditLock;
    }

    public bool IsFileLockedByOther(Guid fileId, Guid userId)
    {
        var state = GetFileStateInternal(fileId).GetAwaiter().GetResult();
        return state?.EditLock != null && state.EditLock.UserId != userId;
    }

    private async Task<FileCollaborationState?> GetFileStateInternal(Guid fileId)
    {
        var key = string.Format(FileStateKey, fileId);
        var json = await _db.StringGetAsync(key);
        if (json.IsNullOrEmpty) return null;
        try
        {
            return JsonSerializer.Deserialize<FileCollaborationState>(json!, JsonOptions) ?? new FileCollaborationState();
        }
        catch
        {
            return new FileCollaborationState();
        }
    }

    private async Task SaveFileState(Guid fileId, FileCollaborationState state)
    {
        var key = string.Format(FileStateKey, fileId);
        var json = JsonSerializer.Serialize(state, JsonOptions);
        await _db.StringSetAsync(key, json, DefaultTtl);
    }

    private static bool RangesOverlap(int aStart, int aEnd, int bStart, int bEnd)
    {
        return aStart <= bEnd && bStart <= aEnd;
    }
}
