using JobAgent.Domain.Common;

namespace JobAgent.Domain.Jobs;

public sealed class JobOpportunity : Entity
{
    private readonly List<string> _requiredSkills = [];
    private readonly List<string> _preferredSkills = [];
    private readonly List<string> _domainTags = [];
    private readonly List<string> _rejectionReasons = [];
    private readonly List<SponsorshipSignal> _sponsorshipSignals = [];

    private JobOpportunity()
    {
    }

    public string ExternalId { get; private init; } = string.Empty;
    public string Source { get; private init; } = string.Empty;
    public string Title { get; private init; } = string.Empty;
    public string Company { get; private init; } = string.Empty;
    public string Country { get; private init; } = string.Empty;
    public string Location { get; private init; } = string.Empty;
    public string Description { get; private init; } = string.Empty;
    public string ApplyUrl { get; private init; } = string.Empty;
    public DateTimeOffset PublishedAtUtc { get; private init; }
    public WorkplaceType WorkplaceType { get; private init; }
    public SponsorshipStatus SponsorshipStatus { get; private set; }
    public int SponsorshipConfidenceScore { get; private set; }
    public bool SponsorshipRequiresManualVerification { get; private set; } = true;
    public string SponsorshipEvidence { get; private set; } = string.Empty;
    public IReadOnlyCollection<SponsorshipSignal> SponsorshipSignals => _sponsorshipSignals.AsReadOnly();
    public LanguageRequirement LanguageRequirement { get; private init; }
    public string? SalaryText { get; private init; }
    public int? CompanyEmployeeCount { get; private init; }
    public bool CompanyIsInternational { get; private init; }
    public int? CompanyCountryCount { get; private init; }
    public IReadOnlyCollection<string> RequiredSkills => _requiredSkills.AsReadOnly();
    public IReadOnlyCollection<string> PreferredSkills => _preferredSkills.AsReadOnly();
    public IReadOnlyCollection<string> DomainTags => _domainTags.AsReadOnly();
    public IReadOnlyCollection<string> RejectionReasons => _rejectionReasons.AsReadOnly();
    public EligibilityStatus EligibilityStatus { get; private set; } = EligibilityStatus.Pending;
    public JobApplicationStatus ApplicationStatus { get; private set; } = JobApplicationStatus.Discovered;
    public JobMatchScore? MatchScore { get; private set; }

    public string DeduplicationKey => !string.IsNullOrWhiteSpace(ExternalId)
        ? $"{Normalize(Source)}|{Normalize(ExternalId)}"
        : $"{Normalize(Company)}|{Normalize(Title)}|{Normalize(Location)}|{Normalize(ApplyUrl)}";

    public static JobOpportunity Create(
        string externalId,
        string source,
        string title,
        string company,
        string country,
        string location,
        string description,
        string applyUrl,
        DateTimeOffset publishedAtUtc,
        WorkplaceType workplaceType,
        SponsorshipStatus sponsorshipStatus,
        string sponsorshipEvidence,
        LanguageRequirement languageRequirement,
        string? salaryText,
        IEnumerable<string>? requiredSkills = null,
        IEnumerable<string>? preferredSkills = null,
        IEnumerable<string>? domainTags = null,
        int? companyEmployeeCount = null,
        bool companyIsInternational = false,
        int? companyCountryCount = null,
        int sponsorshipConfidenceScore = 0,
        bool sponsorshipRequiresManualVerification = true,
        IEnumerable<SponsorshipSignal>? sponsorshipSignals = null)
    {
        Validate(
            source,
            title,
            company,
            country,
            description,
            applyUrl,
            sponsorshipStatus,
            sponsorshipEvidence);

        return Build(
            Guid.NewGuid(),
            externalId,
            source,
            title,
            company,
            country,
            location,
            description,
            applyUrl,
            publishedAtUtc,
            workplaceType,
            sponsorshipStatus,
            sponsorshipEvidence,
            languageRequirement,
            salaryText,
            requiredSkills,
            preferredSkills,
            domainTags,
            companyEmployeeCount,
            companyIsInternational,
            companyCountryCount,
            sponsorshipConfidenceScore,
            sponsorshipRequiresManualVerification,
            sponsorshipSignals);
    }

    public static JobOpportunity Restore(
        Guid id,
        string externalId,
        string source,
        string title,
        string company,
        string country,
        string location,
        string description,
        string applyUrl,
        DateTimeOffset publishedAtUtc,
        WorkplaceType workplaceType,
        SponsorshipStatus sponsorshipStatus,
        string sponsorshipEvidence,
        LanguageRequirement languageRequirement,
        string? salaryText,
        IEnumerable<string>? requiredSkills,
        IEnumerable<string>? preferredSkills,
        IEnumerable<string>? domainTags,
        int? companyEmployeeCount,
        bool companyIsInternational,
        int? companyCountryCount,
        int sponsorshipConfidenceScore,
        bool sponsorshipRequiresManualVerification,
        IEnumerable<SponsorshipSignal>? sponsorshipSignals,
        EligibilityStatus eligibilityStatus,
        JobApplicationStatus applicationStatus,
        IEnumerable<string>? rejectionReasons,
        JobMatchScore? matchScore)
    {
        var job = Build(
            id,
            externalId,
            source,
            title,
            company,
            country,
            location,
            description,
            applyUrl,
            publishedAtUtc,
            workplaceType,
            sponsorshipStatus,
            sponsorshipEvidence,
            languageRequirement,
            salaryText,
            requiredSkills,
            preferredSkills,
            domainTags,
            companyEmployeeCount,
            companyIsInternational,
            companyCountryCount,
            sponsorshipConfidenceScore,
            sponsorshipRequiresManualVerification,
            sponsorshipSignals);

        job.EligibilityStatus = eligibilityStatus;
        job.ApplicationStatus = applicationStatus;
        job.MatchScore = matchScore;
        job._rejectionReasons.AddRange(NormalizeCollection(rejectionReasons));

        return job;
    }

    public void ApplySponsorshipAssessment(SponsorshipAssessment assessment)
    {
        ArgumentNullException.ThrowIfNull(assessment);

        SponsorshipStatus = assessment.Status;
        SponsorshipConfidenceScore = assessment.ConfidenceScore;
        SponsorshipRequiresManualVerification = assessment.RequiresManualVerification;
        SponsorshipEvidence = assessment.EvidenceSummary;

        _sponsorshipSignals.Clear();
        _sponsorshipSignals.AddRange(assessment.Signals);
    }

    public void ApplyEvaluation(
        JobEligibilityDecision decision,
        JobMatchScore? matchScore)
    {
        _rejectionReasons.Clear();
        _rejectionReasons.AddRange(decision.Reasons);
        MatchScore = matchScore;
        EligibilityStatus = decision.Status;

        if (decision.Status == EligibilityStatus.Rejected)
        {
            ApplicationStatus = JobApplicationStatus.Rejected;
            return;
        }

        if (matchScore is null ||
            matchScore.Classification == MatchClassification.Rejected)
        {
            _rejectionReasons.Add(
                "Match score is below the minimum threshold of 50.");
            ApplicationStatus = JobApplicationStatus.Rejected;
            return;
        }

        ApplicationStatus = JobApplicationStatus.Shortlisted;
    }

    public void MarkPackagePrepared()
    {
        if (ApplicationStatus is not (
                JobApplicationStatus.Shortlisted or
                JobApplicationStatus.PackagePrepared))
        {
            throw new DomainException(
                "Only shortlisted jobs can have an application package prepared.");
        }

        ApplicationStatus = JobApplicationStatus.PackagePrepared;
    }

    public void MarkAppliedByUser()
    {
        if (ApplicationStatus != JobApplicationStatus.PackagePrepared)
        {
            throw new DomainException(
                "Prepare the application package before marking the job as applied.");
        }

        ApplicationStatus = JobApplicationStatus.AppliedByUser;
    }

    public void MarkSkipped() =>
        ApplicationStatus = JobApplicationStatus.Skipped;

    private static JobOpportunity Build(
        Guid id,
        string externalId,
        string source,
        string title,
        string company,
        string country,
        string location,
        string description,
        string applyUrl,
        DateTimeOffset publishedAtUtc,
        WorkplaceType workplaceType,
        SponsorshipStatus sponsorshipStatus,
        string sponsorshipEvidence,
        LanguageRequirement languageRequirement,
        string? salaryText,
        IEnumerable<string>? requiredSkills,
        IEnumerable<string>? preferredSkills,
        IEnumerable<string>? domainTags,
        int? companyEmployeeCount,
        bool companyIsInternational,
        int? companyCountryCount,
        int sponsorshipConfidenceScore,
        bool sponsorshipRequiresManualVerification,
        IEnumerable<SponsorshipSignal>? sponsorshipSignals)
    {
        var job = new JobOpportunity
        {
            Id = id,
            ExternalId = externalId?.Trim() ?? string.Empty,
            Source = source.Trim(),
            Title = title.Trim(),
            Company = company.Trim(),
            Country = country.Trim(),
            Location = location?.Trim() ?? string.Empty,
            Description = description.Trim(),
            ApplyUrl = applyUrl.Trim(),
            PublishedAtUtc = publishedAtUtc.ToUniversalTime(),
            WorkplaceType = workplaceType,
            SponsorshipStatus = sponsorshipStatus,
            SponsorshipConfidenceScore = Math.Clamp(sponsorshipConfidenceScore, 0, 100),
            SponsorshipRequiresManualVerification = sponsorshipRequiresManualVerification,
            SponsorshipEvidence = sponsorshipEvidence?.Trim() ?? string.Empty,
            LanguageRequirement = languageRequirement,
            SalaryText = string.IsNullOrWhiteSpace(salaryText) ? null : salaryText.Trim(),
            CompanyEmployeeCount = companyEmployeeCount,
            CompanyIsInternational = companyIsInternational,
            CompanyCountryCount = companyCountryCount
        };

        job._requiredSkills.AddRange(NormalizeCollection(requiredSkills));
        job._preferredSkills.AddRange(NormalizeCollection(preferredSkills));
        job._domainTags.AddRange(NormalizeCollection(domainTags));
        job._sponsorshipSignals.AddRange(sponsorshipSignals ?? []);

        return job;
    }

    private static void Validate(
        string source,
        string title,
        string company,
        string country,
        string description,
        string applyUrl,
        SponsorshipStatus sponsorshipStatus,
        string sponsorshipEvidence)
    {
        if (string.IsNullOrWhiteSpace(source))
            throw new DomainException("Job source is required.");

        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Job title is required.");

        if (string.IsNullOrWhiteSpace(company))
            throw new DomainException("Company is required.");

        if (string.IsNullOrWhiteSpace(country))
            throw new DomainException("Country is required.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Job description is required.");

        if (sponsorshipStatus == SponsorshipStatus.Confirmed &&
            string.IsNullOrWhiteSpace(sponsorshipEvidence))
        {
            throw new DomainException(
                "Confirmed sponsorship requires explicit supporting evidence.");
        }

        if (!Uri.TryCreate(applyUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException(
                "Apply URL must be an absolute HTTP or HTTPS URL.");
        }
    }

    private static IReadOnlyCollection<string> NormalizeCollection(
        IEnumerable<string>? values) =>
        values?
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray()
        ?? Array.Empty<string>();

    private static string Normalize(string value) =>
        value.Trim().ToLowerInvariant();
}
