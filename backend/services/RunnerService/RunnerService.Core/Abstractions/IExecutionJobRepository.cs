using RunnerService.Core.Entities;
using RunnerService.Core.Enums;

namespace RunnerService.Core.Abstractions;

public interface IExecutionJobRepository
{
    Task<ExecutionJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<ExecutionJob>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ExecutionJob>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ExecutionJob> CreateAsync(ExecutionJob job, CancellationToken cancellationToken = default);
    Task UpdateAsync(ExecutionJob job, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<ExecutionJob>> GetByStatusAsync(JobStatus status, CancellationToken cancellationToken = default);
    Task<IEnumerable<ExecutionJob>> GetAllAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
}

