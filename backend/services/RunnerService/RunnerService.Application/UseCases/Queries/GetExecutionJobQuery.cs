using MediatR;
using RunnerService.Application.DTO;

namespace RunnerService.Application.UseCases.Queries;

public class GetExecutionJobQuery : IRequest<ExecutionJobDto?>
{
    public Guid JobId { get; set; }
}

