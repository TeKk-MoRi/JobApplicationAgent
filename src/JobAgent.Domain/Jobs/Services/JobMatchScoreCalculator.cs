using JobAgent.Domain.Candidates;

namespace JobAgent.Domain.Jobs.Services;

public sealed class JobMatchScoreCalculator
{
    public JobMatchScore Calculate(
        CandidateProfile profile,
        JobOpportunity job)
    {
        var candidateSkills = BuildCandidateSkillIndex(profile);

        var matchedRequired = job.RequiredSkills
            .Where(skill => candidateSkills.Contains(Normalize(skill)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var missingRequired = job.RequiredSkills
            .Where(skill => !candidateSkills.Contains(Normalize(skill)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var matchedPreferred = job.PreferredSkills
            .Where(skill => candidateSkills.Contains(Normalize(skill)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var technical = CalculateTechnicalScore(
            job.RequiredSkills.Count,
            matchedRequired.Length,
            job.PreferredSkills.Count,
            matchedPreferred.Length);

        var sponsorship = job.SponsorshipStatus switch
        {
            SponsorshipStatus.Confirmed => 20m,
            SponsorshipStatus.Likely => 15m,
            SponsorshipStatus.Unknown => 5m,
            SponsorshipStatus.NotAvailable => 0m,
            _ => 0m
        };
        var seniority = profile.TargetTitles.Any(title => TitleMatches(title, job.Title)) ? 15m : 8m;
        var domain = CalculateDomainScore(profile.Domains, job.DomainTags, job.Description);
        var country = profile.TargetCountries.Any(country => CountryMatches(country, job.Country)) ? 10m : 0m;
        var language = job.LanguageRequirement switch
        {
            LanguageRequirement.EnglishOnly => 10m,
            LanguageRequirement.LocalLanguagePreferred => 7m,
            LanguageRequirement.Unknown => 5m,
            LanguageRequirement.LocalLanguageRequired => 0m,
            _ => 0m
        };
        var compensation = string.IsNullOrWhiteSpace(job.SalaryText) ? 2m : 5m;

        var total = decimal.Round(
            technical + sponsorship + seniority + domain + country + language + compensation,
            1,
            MidpointRounding.AwayFromZero);

        var classification = total switch
        {
            >= 80m => MatchClassification.Excellent,
            >= 65m => MatchClassification.Good,
            >= 50m => MatchClassification.ManualReview,
            _ => MatchClassification.Rejected
        };

        var matchedSkills = matchedRequired
            .Concat(matchedPreferred)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(skill => skill)
            .ToArray();

        return new JobMatchScore(
            total,
            technical,
            sponsorship,
            seniority,
            domain,
            country,
            language,
            compensation,
            classification,
            matchedSkills,
            missingRequired);
    }

    private static decimal CalculateTechnicalScore(
        int requiredCount,
        int matchedRequiredCount,
        int preferredCount,
        int matchedPreferredCount)
    {
        if (requiredCount == 0 && preferredCount == 0)
            return 15m;

        var requiredWeight = requiredCount * 2m;
        var preferredWeight = preferredCount;
        var possible = requiredWeight + preferredWeight;
        var achieved = matchedRequiredCount * 2m + matchedPreferredCount;

        return decimal.Round(30m * achieved / possible, 1, MidpointRounding.AwayFromZero);
    }

    private static decimal CalculateDomainScore(
        IReadOnlyCollection<string> candidateDomains,
        IReadOnlyCollection<string> jobDomainTags,
        string description)
    {
        if (candidateDomains.Count == 0)
            return 0m;

        var searchableText = string.Join(" ", jobDomainTags.Append(description));
        var matches = candidateDomains.Count(domain =>
            searchableText.Contains(domain, StringComparison.OrdinalIgnoreCase));

        return Math.Min(10m, matches * 3.5m);
    }

    private static HashSet<string> BuildCandidateSkillIndex(CandidateProfile profile)
    {
        var values = profile.Skills
            .Where(skill => skill.Category != ExperienceCategory.Planned)
            .SelectMany(skill => skill.Aliases.Append(skill.Name))
            .Select(Normalize);

        return values.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static bool TitleMatches(string target, string actual)
    {
        var normalizedTarget = Normalize(target);
        var normalizedActual = Normalize(actual);

        return normalizedActual.Contains(normalizedTarget, StringComparison.Ordinal) ||
               normalizedTarget.Contains(normalizedActual, StringComparison.Ordinal) ||
               ((normalizedActual.Contains(".net", StringComparison.Ordinal) ||
                 normalizedActual.Contains("backend", StringComparison.Ordinal)) &&
                (normalizedActual.Contains("senior", StringComparison.Ordinal) ||
                 normalizedActual.Contains("lead", StringComparison.Ordinal)));
    }

    private static bool CountryMatches(string configured, string actual)
    {
        var left = Normalize(configured);
        var right = Normalize(actual);

        return left == right ||
               (left == "united kingdom" && right == "uk") ||
               (left == "uk" && right == "united kingdom") ||
               (left == "the netherlands" && right == "netherlands") ||
               (left == "netherlands" && right == "the netherlands");
    }

    private static string Normalize(string value) =>
        value.Trim().ToLowerInvariant();
}
