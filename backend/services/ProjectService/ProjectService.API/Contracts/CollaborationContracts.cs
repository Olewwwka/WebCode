using System.Collections.Concurrent;

namespace ProjectService.API.Contracts;

public record ParticipantDto(
    Guid UserId,
    string Name,
    string AvatarUrl,
    string Color);

public record CursorDto(
    Guid UserId,
    Guid FileId,
    int Line,
    int Column,
    int? EndLine,
    int? EndColumn);

public record LineLockDto(
    Guid UserId,
    Guid FileId,
    int StartLine,
    int EndLine);

public record FilePresenceDto(
    Guid FileId,
    IReadOnlyCollection<ParticipantDto> Participants);

public record ChangeRecordDto(
    Guid Id,
    Guid UserId,
    Guid FileId,
    DateTime Timestamp,
    string Patch,
    string? PreviousContent,
    int StartLine,
    int EndLine);

public record FileLockDto(
    Guid FileId,
    Guid UserId,
    string UserName,
    DateTime LockedAt);

public class FileCollaborationState
{
    public ConcurrentDictionary<Guid, ParticipantDto> Participants { get; } = new();
    public ConcurrentDictionary<Guid, CursorDto> Cursors { get; } = new();
    public List<LineLockDto> Locks { get; } = new();
    public LinkedList<ChangeRecordDto> History { get; } = new();
    public Guid ProjectId { get; set; }
    public FileLockDto? EditLock { get; set; }
}
