using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;

namespace JobAgent.Application.Common.Interfaces;

public interface IApplicationPackageGenerator
{
    Task<ApplicationPackageDescriptor> GenerateAsync(
        JobOpportunity job,
        CandidateProfile profile,
        CancellationToken cancellationToken);
}
