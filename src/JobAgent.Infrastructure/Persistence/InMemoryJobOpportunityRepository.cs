using System.Collections.Concurrent;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Domain.Jobs;

namespace JobAgent.Infrastructure.Persistence;

public sealed class InMemoryJobOpportunityRepository : IJobOpportunityRepository
{
    private readonly ConcurrentDictionary<Guid, JobOpportunity> _jobs = new();
    private readonly ConcurrentDictionary<string, Guid> _deduplicationIndex =
        new(StringComparer.OrdinalIgnoreCase);

    public Task UpsertRangeAsync(
        IReadOnlyCollection<JobOpportunity> jobs,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (var job in jobs)
        {
            if (_deduplicationIndex.TryGetValue(job.DeduplicationKey, out var existingId) &&
                existingId != job.Id)
            {
                _jobs.TryRemove(existingId, out _);
            }

            _jobs[job.Id] = job;
            _deduplicationIndex[job.DeduplicationKey] = job.Id;
        }

        return Task.CompletedTask;
    }

    public Task<JobOpportunity?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _jobs.TryGetValue(id, out var job);
        return Task.FromResult(job);
    }

    public Task<IReadOnlyCollection<JobOpportunity>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyCollection<JobOpportunity> jobs = _jobs.Values.ToArray();
        return Task.FromResult(jobs);
    }
}
