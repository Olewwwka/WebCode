namespace NotificationService.Core.Entities;

public class UserNotificationSettings
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Channel { get; set; } = string.Empty; 
    public bool Enabled { get; set; } = true;
    public DateTime? MuteUntil { get; set; }
    public string? Filters { get; set; } 
}
