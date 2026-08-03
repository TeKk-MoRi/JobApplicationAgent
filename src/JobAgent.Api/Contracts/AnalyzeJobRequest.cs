using JobAgent.Domain.Jobs;

namespace JobAgent.Api.Contracts;

public sealed record AnalyzeJobRequest(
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
    JobFreshnessWindow FreshnessWindow);
