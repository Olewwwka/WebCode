namespace ChatService.DAL.Entities;

public enum ConversationType
{
    Project = 1,
    Direct = 2
}

public class Conversation
{
    public Guid Id { get; set; }
    public ConversationType Type { get; set; }
    public Guid? ProjectId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Participant> Participants { get; set; } = new List<Participant>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
