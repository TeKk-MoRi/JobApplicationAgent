using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Common.Results;
using JobAgent.Application.Jobs.Common;
using JobAgent.Domain.Jobs;
using MediatR;

namespace JobAgent.Application.Jobs.SearchJobs;

public sealed record SearchJobsCommand(JobFreshnessWindow FreshnessWindow)
    : IRequest<Result<SearchJobsResponse>>;

public sealed record SearchJobsResponse(
    int SourcesAttempted,
    int JobsDiscovered,
    int JobsAfterDeduplication,
    int Shortlisted,
    int NeedsReview,
    int Rejected,
    IReadOnlyCollection<string> SourceErrors,
    IReadOnlyCollection<JobOpportunityResponse> Jobs);

public sealed class SearchJobsCommandHandler(
    IEnumerable<IJobSource> jobSources,
    IJobOpportunityRepository repository,
    ICandidateProfileProvider candidateProfileProvider,
    JobEvaluationService evaluationService,
    TimeProvider timeProvider)
    : IRequestHandler<SearchJobsCommand, Result<SearchJobsResponse>>
{
    public async Task<Result<SearchJobsResponse>> Handle(
        SearchJobsCommand request,
        CancellationToken cancellationToken)
    {
        var profile = await candidateProfileProvider.GetAsync(cancellationToken);

        var criteria = new JobSearchCriteria(
            profile.TargetTitles,
            profile.TargetCountries,
            request.FreshnessWindow,
            ExcludeRemote: true,
            RequireSponsorshipSupport: true);

        var discovered = new List<JobOpportunity>();
        var sourceErrors = new List<string>();
        var sources = jobSources.ToArray();

        foreach (var source in sources)
        {
            try
            {
                var sourceJobs = await source.SearchAsync(criteria, cancellationToken);
                discovered.AddRange(sourceJobs);
            }
            catch (Exception exception)
            {
                sourceErrors.Add($"{source.Name}: {exception.Message}");
            }
        }

        var deduplicated = discovered
            .GroupBy(job => job.DeduplicationKey, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(job => job.PublishedAtUtc)
                .First())
            .ToArray();

        var utcNow = timeProvider.GetUtcNow();

        foreach (var job in deduplicated)
            evaluationService.Evaluate(job, profile, criteria, utcNow);

        await repository.UpsertRangeAsync(deduplicated, cancellationToken);

        var ordered = deduplicated
            .OrderByDescending(job => job.MatchScore?.Total ?? -1)
            .ThenByDescending(job => job.PublishedAtUtc)
            .Select(JobOpportunityResponse.FromDomain)
            .ToArray();

        var response = new SearchJobsResponse(
            sources.Length,
            discovered.Count,
            deduplicated.Length,
            deduplicated.Count(job =>
                job.ApplicationStatus == JobApplicationStatus.Shortlisted),
            deduplicated.Count(job =>
                job.EligibilityStatus == EligibilityStatus.NeedsReview),
            deduplicated.Count(job =>
                job.ApplicationStatus == JobApplicationStatus.Rejected),
            sourceErrors,
            ordered);

        return Result<SearchJobsResponse>.Success(response);
    }
}
