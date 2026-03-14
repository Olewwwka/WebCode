using AutoMapper;
using ChatService.BLL.Models;
using ChatService.DAL.Entities;

namespace ChatService.BLL.Mappings;

public class ChatMappingProfile : Profile
{
    public ChatMappingProfile()
    {
        CreateMap<Message, MessageDto>();
        CreateMap<Participant, ParticipantDto>()
            .ConstructUsing(src => new ParticipantDto(src.UserId, src.IsOnline, src.LastSeenAt));

        CreateMap<Conversation, ChatSummaryDto>()
            .ConstructUsing(src => new ChatSummaryDto(
                src.Id,
                src.Type.ToString().ToLowerInvariant(),
                src.ProjectId,
                src.Participants.Select(p => new ParticipantDto(p.UserId, p.IsOnline, p.LastSeenAt)),
                src.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => new MessageDto(m.Id, m.SenderId, m.Content, m.CreatedAt))
                    .FirstOrDefault()));

        CreateMap<Conversation, ChatDetailsDto>()
            .ConstructUsing(src => new ChatDetailsDto(
                src.Id,
                src.Type.ToString().ToLowerInvariant(),
                src.ProjectId,
                src.Participants.Select(p => new ParticipantDto(p.UserId, p.IsOnline, p.LastSeenAt)),
                src.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .Take(50)
                    .OrderBy(m => m.CreatedAt)
                    .Select(m => new MessageDto(m.Id, m.SenderId, m.Content, m.CreatedAt))));
    }
}
