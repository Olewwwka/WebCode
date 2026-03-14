using RunnerService.Core.Enums;

namespace RunnerService.Application.DTO;

public class ExecutionJobDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public ExecutionLanguage Language { get; set; }
    public string? Code { get; set; }
    public string? FilePath { get; set; }
    public JobStatus Status { get; set; }
    public string? Output { get; set; }
    public string? Error { get; set; }
    public int ExitCode { get; set; }
    public TimeSpan ExecutionTime { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class CreateExecutionJobRequest
{
    
    public ExecutionLanguage Language { get; set; }
    public string? Code { get; set; } 
    public bool UseProjectFiles { get; set; } = false;
    public string? EntryPoint { get; set; } 
    public string? Input { get; set; }
    public int? TimeoutSeconds { get; set; }
    public ResourceLimitsDto? ResourceLimits { get; set; }
}

public class ResourceLimitsDto
{
    public string? Cpu { get; set; }
    public string? Memory { get; set; }
    public int? TimeoutSeconds { get; set; }
}

