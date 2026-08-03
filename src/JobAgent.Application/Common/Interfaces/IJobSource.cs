using JobAgent.Domain.Jobs;

namespace JobAgent.Application.Common.Interfaces;

public interface IJobSource
{
    string Name { get; }

    Task<IReadOnlyCollection<JobOpportunity>> SearchAsync(
        JobSearchCriteria criteria,
        CancellationToken cancellationToken);
}
