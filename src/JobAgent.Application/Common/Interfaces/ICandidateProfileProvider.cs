using JobAgent.Domain.Candidates;

namespace JobAgent.Application.Common.Interfaces;

public interface ICandidateProfileProvider
{
    Task<CandidateProfile> GetAsync(CancellationToken cancellationToken);
}
