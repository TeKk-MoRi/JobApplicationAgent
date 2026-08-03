using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Common.Results;
using JobAgent.Application.Jobs.Common;
using JobAgent.Domain.Common;
using JobAgent.Domain.Jobs;
using MediatR;

namespace JobAgent.Application.Jobs.ImportJob;

public sealed record ImportJobCommand(
    string ExternalId,
    string Source,
    string Title,
    string Company,
    string Country,
    string Location,
    string Description,
    string ApplyUrl,
    DateTimeOffset PublishedAtUtc,
    WorkplaceType WorkplaceType,
    SponsorshipStatus SponsorshipStatus,
    string SponsorshipEvidence,
    LanguageRequirement LanguageRequirement,
    string? SalaryText,
    IReadOnlyCollection<string> RequiredSkills,
    IReadOnlyCollection<string> PreferredSkills,
    IReadOnlyCollection<string> DomainTags,
    JobFreshnessWindow FreshnessWindow)
    : IRequest<Result<JobOpportunityResponse>>;

public sealed class ImportJobCommandHandler(
    IJobOpportunityRepository repository,
    ICandidateProfileProvider candidateProfileProvider,
    JobEvaluationService evaluationService,
    TimeProvider timeProvider)
    : IRequestHandler<ImportJobCommand, Result<JobOpportunityResponse>>
{
    public async Task<Result<JobOpportunityResponse>> Handle(
        ImportJobCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var profile = await candidateProfileProvider.GetAsync(cancellationToken);
            var criteria = new JobSearchCriteria(
                profile.TargetTitles,
                profile.TargetCountries,
                request.FreshnessWindow,
                ExcludeRemote: true,
                RequireSponsorshipSupport: true);

            var job = JobOpportunity.Create(
                request.ExternalId,
                request.Source,
                request.Title,
                request.Company,
                request.Country,
                request.Location,
                request.Description,
                request.ApplyUrl,
                request.PublishedAtUtc,
                request.WorkplaceType,
                request.SponsorshipStatus,
                request.SponsorshipEvidence,
                request.LanguageRequirement,
                request.SalaryText,
                request.RequiredSkills,
                request.PreferredSkills,
                request.DomainTags);

            evaluationService.Evaluate(job, profile, criteria, timeProvider.GetUtcNow());
            await repository.UpsertRangeAsync([job], cancellationToken);

            return Result<JobOpportunityResponse>.Success(
                JobOpportunityResponse.FromDomain(job));
        }
        catch (DomainException exception)
        {
            return Result<JobOpportunityResponse>.ValidationFailure(
                "Job.Invalid",
                exception.Message);
        }
    }
}
