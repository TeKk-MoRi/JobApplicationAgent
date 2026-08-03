using JobAgent.Domain.Jobs;

namespace JobAgent.Api.Contracts;

public sealed record ImportJobRequest(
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
    JobFreshnessWindow FreshnessWindow);
