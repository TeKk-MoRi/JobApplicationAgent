using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;

namespace JobAgent.Application.Common.Interfaces;

public interface IApplicationPromptBuilder
{
    string Build(CandidateProfile profile, JobOpportunity job);
}
