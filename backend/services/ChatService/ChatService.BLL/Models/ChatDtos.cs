namespace ChatService.BLL.Models;

public record ParticipantDto(Guid UserId, bool IsOnline, DateTime? LastSeenAt);

public record MessageDto(Guid Id, Guid SenderId, string Content, DateTime CreatedAt);

public record ChatSummaryDto(
    Guid Id,
    string Type,
    Guid? ProjectId,
    IEnumerable<ParticipantDto> Participants,
    MessageDto? LastMessage);

public record ChatDetailsDto(
    Guid Id,
    string Type,
    Guid? ProjectId,
    IEnumerable<ParticipantDto> Participants,
    IEnumerable<MessageDto> Messages);

public record SendMessageRequest(string Content);

public record DirectChatRequest(Guid TargetUserId);
