using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;
using JobAgent.Domain.Jobs.Services;

namespace JobAgent.Application.Jobs.Common;

public sealed class JobEvaluationService(
    JobEligibilityPolicy eligibilityPolicy,
    JobMatchScoreCalculator scoreCalculator)
{
    public void Evaluate(
        JobOpportunity job,
        CandidateProfile profile,
        JobSearchCriteria criteria,
        DateTimeOffset utcNow)
    {
        var eligibility = eligibilityPolicy.Evaluate(job, criteria, utcNow);
        var score = eligibility.CanBeScored
            ? scoreCalculator.Calculate(profile, job)
            : null;

        job.ApplyEvaluation(eligibility, score);
    }
}
