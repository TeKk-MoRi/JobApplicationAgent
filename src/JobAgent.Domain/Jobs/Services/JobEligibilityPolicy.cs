namespace JobAgent.Domain.Jobs.Services;

public sealed class JobEligibilityPolicy
{
    public JobEligibilityDecision Evaluate(
        JobOpportunity job,
        JobSearchCriteria criteria,
        DateTimeOffset utcNow)
    {
        var rejectionReasons = new List<string>();
        var reviewReasons = new List<string>();

        if (!criteria.TargetCountries.Any(country =>
                EquivalentCountry(country, job.Country)))
        {
            rejectionReasons.Add(
                $"Country '{job.Country}' is outside the configured migration targets.");
        }

        if (!criteria.TargetTitles.Any(title =>
                TitleMatches(title, job.Title)))
        {
            rejectionReasons.Add(
                $"Title '{job.Title}' does not match a configured target title.");
        }

        if (criteria.ExcludeRemote &&
            job.WorkplaceType == WorkplaceType.Remote)
        {
            rejectionReasons.Add(
                "Remote-only roles are excluded because the goal is relocation.");
        }

        EvaluateSponsorship(
            job,
            criteria,
            rejectionReasons,
            reviewReasons);

        var age = utcNow - job.PublishedAtUtc;

        if (age < TimeSpan.Zero)
        {
            reviewReasons.Add(
                "The published date is in the future and needs verification.");
        }
        else if (age > criteria.MaximumAge)
        {
            rejectionReasons.Add(
                $"Job is older than the selected " +
                $"{Describe(criteria.FreshnessWindow)} window.");
        }

        if (job.LanguageRequirement == LanguageRequirement.LocalLanguageRequired)
        {
            reviewReasons.Add(
                "The posting requires a local language. Confirm your eligibility before applying.");
        }

        if (rejectionReasons.Count > 0)
            return JobEligibilityDecision.Rejected(rejectionReasons);

        if (reviewReasons.Count > 0)
            return JobEligibilityDecision.NeedsReview(reviewReasons);

        return JobEligibilityDecision.Eligible();
    }

    private static void EvaluateSponsorship(
        JobOpportunity job,
        JobSearchCriteria criteria,
        ICollection<string> rejectionReasons,
        ICollection<string> reviewReasons)
    {
        if (!criteria.RequireSponsorshipSupport)
            return;

        switch (job.SponsorshipStatus)
        {
            case SponsorshipStatus.Confirmed:
            case SponsorshipStatus.Likely:
                return;

            case SponsorshipStatus.Unknown:
                reviewReasons.Add(
                    "The posting does not state whether visa sponsorship " +
                    "or work-permit support is available.");
                return;

            case SponsorshipStatus.NotAvailable:
                rejectionReasons.Add(
                    "The employer explicitly states that visa sponsorship " +
                    "or work-permit support is unavailable.");
                return;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(job.SponsorshipStatus),
                    job.SponsorshipStatus,
                    "Unsupported sponsorship status.");
        }
    }

    private static bool TitleMatches(
        string targetTitle,
        string actualTitle)
    {
        var target = Normalize(targetTitle);
        var actual = Normalize(actualTitle);

        if (actual.Contains(target, StringComparison.Ordinal) ||
            target.Contains(actual, StringComparison.Ordinal))
        {
            return true;
        }

        var isDotNetRole =
            actual.Contains(".net", StringComparison.Ordinal) ||
            actual.Contains("dotnet", StringComparison.Ordinal);

        var isBackendRole =
            actual.Contains("backend", StringComparison.Ordinal) ||
            actual.Contains("software engineer", StringComparison.Ordinal);

        var hasExpectedSeniority =
            actual.Contains("senior", StringComparison.Ordinal) ||
            actual.Contains("lead", StringComparison.Ordinal) ||
            actual.Contains("technical lead", StringComparison.Ordinal);

        return hasExpectedSeniority && (isDotNetRole || isBackendRole);
    }

    private static bool EquivalentCountry(
        string configuredCountry,
        string actualCountry)
    {
        var configured = Normalize(configuredCountry);
        var actual = Normalize(actualCountry);

        if (configured == actual)
            return true;

        return (configured, actual) switch
        {
            ("united kingdom", "uk") => true,
            ("uk", "united kingdom") => true,
            ("the netherlands", "netherlands") => true,
            ("netherlands", "the netherlands") => true,
            _ => false
        };
    }

    private static string Normalize(string value) =>
        value.Trim().ToLowerInvariant();

    private static string Describe(JobFreshnessWindow window) =>
        window == JobFreshnessWindow.Past24Hours
            ? "24-hour"
            : "7-day";
}
