using ProjectService.Core.Enums;

namespace ProjectService.Application.DTO;

public class ProjectHistoryDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid ActorId { get; set; }
    public ProjectActions Action { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

