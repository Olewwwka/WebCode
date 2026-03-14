using Microsoft.EntityFrameworkCore;
using RunnerService.Core.Abstractions;
using RunnerService.Core.Entities;
using RunnerService.Core.Enums;
using RunnerService.Infrastructure.Data;

namespace RunnerService.Infrastructure.Repositories;

public class ExecutionJobRepository : IExecutionJobRepository
{
    private readonly RunnerServiceDbContext _context;

    public ExecutionJobRepository(RunnerServiceDbContext context)
    {
        _context = context;
    }

    public async Task<ExecutionJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.ExecutionJobs
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<ExecutionJob>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await _context.ExecutionJobs
            .Where(j => j.ProjectId == projectId)
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ExecutionJob>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.ExecutionJobs
            .Where(j => j.UserId == userId)
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<ExecutionJob> CreateAsync(ExecutionJob job, CancellationToken cancellationToken = default)
    {
        _context.ExecutionJobs.Add(job);
        await _context.SaveChangesAsync(cancellationToken);
        return job;
    }

    public async Task UpdateAsync(ExecutionJob job, CancellationToken cancellationToken = default)
    {
        _context.ExecutionJobs.Update(job);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var job = await GetByIdAsync(id, cancellationToken);
        if (job != null)
        {
            _context.ExecutionJobs.Remove(job);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<IEnumerable<ExecutionJob>> GetByStatusAsync(JobStatus status, CancellationToken cancellationToken = default)
    {
        return await _context.ExecutionJobs
            .Where(j => j.Status == status)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ExecutionJob>> GetAllAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return await _context.ExecutionJobs
            .OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.ExecutionJobs.CountAsync(cancellationToken);
    }
}

