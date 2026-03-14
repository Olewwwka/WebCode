namespace NotificationService.Core.Entities;

public class ProcessedEvent
{
    public Guid Id { get; set; }
    public string EventId { get; set; } = string.Empty;
    public string ConsumerService { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}
