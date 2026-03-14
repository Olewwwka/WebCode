using AutoMapper;
using MediatR;
using RunnerService.Application.DTO;
using RunnerService.Application.UseCases.Queries;
using RunnerService.Core.Abstractions;
using RunnerService.Core.Exceptions;

namespace RunnerService.Application.UseCases.QueryHandlers;

public class GetExecutionJobQueryHandler : IRequestHandler<GetExecutionJobQuery, ExecutionJobDto?>
{
    private readonly IExecutionJobRepository _jobRepository;
    private readonly IMapper _mapper;

    public GetExecutionJobQueryHandler(
        IExecutionJobRepository jobRepository,
        IMapper mapper)
    {
        _jobRepository = jobRepository;
        _mapper = mapper;
    }

    public async Task<ExecutionJobDto?> Handle(GetExecutionJobQuery request, CancellationToken cancellationToken)
    {
        var job = await _jobRepository.GetByIdAsync(request.JobId, cancellationToken);
        if (job == null)
            return null;

        return _mapper.Map<ExecutionJobDto>(job);
    }
}

