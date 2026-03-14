using RunnerService.Core.Enums;

namespace RunnerService.Core.Entities;

public class ExecutionJob
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public ExecutionLanguage Language { get; set; }
    public string? Code { get; set; } 
    public string? Input { get; set; }
    public string? FilePath { get; set; } 
    public JobStatus Status { get; set; }
    public string? Output { get; set; }
    public string? Error { get; set; }
    public int ExitCode { get; set; }
    public TimeSpan ExecutionTime { get; set; }
    public string? PodName { get; set; } 
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? TimeoutSeconds { get; set; }
    public string? ResourceLimits { get; set; } 
}

