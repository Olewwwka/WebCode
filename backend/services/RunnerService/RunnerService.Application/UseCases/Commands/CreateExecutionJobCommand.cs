using MediatR;
using RunnerService.Application.DTO;
using RunnerService.Core.Enums;

namespace RunnerService.Application.UseCases.Commands;

public class CreateExecutionJobCommand : IRequest<ExecutionJobDto>
{
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public ExecutionLanguage Language { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool UseProjectFiles { get; set; } = false;
    public string? EntryPoint { get; set; }
    
    public string? Input { get; set; }
    public int? TimeoutSeconds { get; set; }
    public ResourceLimitsDto? ResourceLimits { get; set; }
}

