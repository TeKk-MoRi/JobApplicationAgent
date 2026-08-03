namespace JobAgent.Domain.Jobs;

public sealed record SponsorshipAssessmentInput(
    string JobTitle,
    string Description,
    string Country,
    LanguageRequirement LanguageRequirement,
    int? CompanyEmployeeCount,
    bool CompanyIsInternational,
    int? CompanyCountryCount,
    bool RelocationMentioned,
    SponsorshipStatus? SourceStatus = null,
    string? SourceEvidence = null);
