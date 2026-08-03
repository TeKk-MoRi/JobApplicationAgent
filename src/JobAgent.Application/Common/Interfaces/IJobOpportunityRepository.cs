using JobAgent.Domain.Jobs;

namespace JobAgent.Application.Common.Interfaces;

public interface IJobOpportunityRepository
{
    Task UpsertRangeAsync(
        IReadOnlyCollection<JobOpportunity> jobs,
        CancellationToken cancellationToken);

    Task<JobOpportunity?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<JobOpportunity>> GetAllAsync(
        CancellationToken cancellationToken);
}
