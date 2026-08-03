using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Common.Results;
using JobAgent.Application.Jobs.Common;
using JobAgent.Domain.Common;
using JobAgent.Domain.Jobs;
using JobAgent.Domain.Jobs.Services;
using MediatR;

namespace JobAgent.Application.Jobs.AnalyzeJob;

public sealed record AnalyzeJobCommand(
    string? ExternalId,
    string Source,
    string Title,
    string Company,
    string Country,
    string Location,
    string Description,
    string ApplyUrl,
    DateTimeOffset? PublishedAtUtc,
    WorkplaceType WorkplaceType,
    int? CompanyEmployeeCount,
    bool CompanyIsInternational,
    int? CompanyCountryCount,
    bool RelocationMentioned,
    string? SalaryText,
    SponsorshipStatus? SourceSponsorshipStatus,
    string? SourceSponsorshipEvidence,
    JobFreshnessWindow FreshnessWindow)
    : IRequest<Result<JobOpportunityResponse>>;

public sealed class AnalyzeJobCommandHandler(
    IJobOpportunityRepository repository,
    ICandidateProfileProvider candidateProfileProvider,
    IJobDescriptionAnalyzer descriptionAnalyzer,
    SponsorshipAssessmentService sponsorshipAssessmentService,
    JobEvaluationService evaluationService,
    TimeProvider timeProvider)
    : IRequestHandler<AnalyzeJobCommand, Result<JobOpportunityResponse>>
{
    public async Task<Result<JobOpportunityResponse>> Handle(
        AnalyzeJobCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var profile = await candidateProfileProvider.GetAsync(cancellationToken);
            var descriptionAnalysis = descriptionAnalyzer.Analyze(
                request.Title,
                request.Description,
                profile);

            var assessment = sponsorshipAssessmentService.Assess(
                new SponsorshipAssessmentInput(
                    request.Title,
                    request.Description,
                    request.Country,
                    descriptionAnalysis.LanguageRequirement,
                    request.CompanyEmployeeCount,
                    request.CompanyIsInternational,
                    request.CompanyCountryCount,
                    request.RelocationMentioned ||
                    descriptionAnalysis.RelocationMentioned,
                    request.SourceSponsorshipStatus,
                    request.SourceSponsorshipEvidence));

            var job = JobOpportunity.Create(
                request.ExternalId ?? Guid.NewGuid().ToString("N"),
                request.Source,
                request.Title,
                request.Company,
                request.Country,
                request.Location,
                request.Description,
                request.ApplyUrl,
                request.PublishedAtUtc ?? timeProvider.GetUtcNow(),
                request.WorkplaceType,
                assessment.Status,
                assessment.EvidenceSummary,
                descriptionAnalysis.LanguageRequirement,
                request.SalaryText,
                descriptionAnalysis.RequiredSkills,
                descriptionAnalysis.PreferredSkills,
                descriptionAnalysis.DomainTags,
                request.CompanyEmployeeCount,
                request.CompanyIsInternational,
                request.CompanyCountryCount,
                assessment.ConfidenceScore,
                assessment.RequiresManualVerification,
                assessment.Signals);

            var criteria = new JobSearchCriteria(
                profile.TargetTitles,
                profile.TargetCountries,
                request.FreshnessWindow,
                ExcludeRemote: true,
                RequireSponsorshipSupport: true);

            evaluationService.Evaluate(
                job,
                profile,
                criteria,
                timeProvider.GetUtcNow());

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
