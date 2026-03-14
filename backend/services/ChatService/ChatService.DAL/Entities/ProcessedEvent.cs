namespace ChatService.DAL.Entities;

public class ProcessedEvent
{
    public int Id { get; set; }
    public string EventId { get; set; } = string.Empty;
    public string ConsumerService { get; set; } = "ChatService";
    public DateTime HandledAt { get; set; } = DateTime.UtcNow;
}
