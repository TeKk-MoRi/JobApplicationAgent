using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;

namespace JobAgent.Application.Common.Interfaces;

public interface IJobDescriptionAnalyzer
{
    JobDescriptionAnalysis Analyze(
        string jobTitle,
        string description,
        CandidateProfile profile);
}
