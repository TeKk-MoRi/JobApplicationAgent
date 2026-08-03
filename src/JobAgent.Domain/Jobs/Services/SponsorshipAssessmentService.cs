using System.Text.RegularExpressions;

namespace JobAgent.Domain.Jobs.Services;

public sealed partial class SponsorshipAssessmentService
{
    private static readonly HashSet<string> EnglishSignalCountries =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Netherlands",
            "The Netherlands",
            "Germany",
            "Finland",
            "Norway"
        };

    public SponsorshipAssessment Assess(SponsorshipAssessmentInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var text = Normalize(input.Description);
        var signals = new List<SponsorshipSignal>();

        if (input.SourceStatus == SponsorshipStatus.NotAvailable)
        {
            signals.Add(new SponsorshipSignal(
                "source-no-sponsorship",
                "The source explicitly marks sponsorship as unavailable.",
                -100,
                SponsorshipSignalType.HardNegative,
                input.SourceEvidence ?? string.Empty));

            return CreateHardResult(SponsorshipStatus.NotAvailable, signals);
        }

        var hardNegative = FindFirst(text, HardNegativePatterns());
        if (hardNegative is not null)
        {
            signals.Add(new SponsorshipSignal(
                "explicit-work-authorization-restriction",
                "The posting contains an explicit work-authorization or no-sponsorship restriction.",
                -100,
                SponsorshipSignalType.HardNegative,
                hardNegative));

            return CreateHardResult(SponsorshipStatus.NotAvailable, signals);
        }

        if (input.SourceStatus == SponsorshipStatus.Confirmed)
        {
            signals.Add(new SponsorshipSignal(
                "source-confirmed-sponsorship",
                "The source explicitly confirms visa sponsorship or work-permit support.",
                100,
                SponsorshipSignalType.HardPositive,
                input.SourceEvidence ?? string.Empty));

            return CreateHardResult(SponsorshipStatus.Confirmed, signals);
        }

        var hardPositive = FindFirst(text, HardPositivePatterns());
        if (hardPositive is not null)
        {
            signals.Add(new SponsorshipSignal(
                "explicit-sponsorship",
                "The posting explicitly mentions visa sponsorship, immigration, or work-permit support.",
                100,
                SponsorshipSignalType.HardPositive,
                hardPositive));

            return CreateHardResult(SponsorshipStatus.Confirmed, signals);
        }

        AddCompanySizeSignal(input.CompanyEmployeeCount, signals);

        if (input.CompanyIsInternational)
        {
            signals.Add(new SponsorshipSignal(
                "international-company",
                "The employer is identified as an international company.",
                20,
                SponsorshipSignalType.Positive,
                "Company metadata"));
        }

        if (input.CompanyCountryCount is >= 3)
        {
            var points = input.CompanyCountryCount >= 10 ? 15 : 10;
            signals.Add(new SponsorshipSignal(
                "multi-country-presence",
                $"The employer operates in {input.CompanyCountryCount} countries.",
                points,
                SponsorshipSignalType.Positive,
                "Company metadata"));
        }

        if (input.RelocationMentioned || RelocationPattern().IsMatch(text))
        {
            signals.Add(new SponsorshipSignal(
                "relocation-support",
                "The posting mentions relocation support or a relocation package.",
                40,
                SponsorshipSignalType.Positive,
                ExtractMatch(text, RelocationPattern())));
        }

        if (input.LanguageRequirement == LanguageRequirement.EnglishOnly)
        {
            var points = EnglishSignalCountries.Contains(input.Country) ? 10 : 2;
            signals.Add(new SponsorshipSignal(
                "english-description",
                "The role is suitable for an English-speaking applicant.",
                points,
                SponsorshipSignalType.Positive,
                input.Country));
        }
        else if (input.LanguageRequirement == LanguageRequirement.LocalLanguageRequired)
        {
            signals.Add(new SponsorshipSignal(
                "local-language-required",
                "A local language is required.",
                -25,
                SponsorshipSignalType.Negative,
                input.Country));
        }
        else if (input.LanguageRequirement == LanguageRequirement.LocalLanguagePreferred)
        {
            signals.Add(new SponsorshipSignal(
                "local-language-preferred",
                "A local language is preferred but not mandatory.",
                -5,
                SponsorshipSignalType.Negative,
                input.Country));
        }

        if (IsSeniorTechnicalRole(input.JobTitle))
        {
            signals.Add(new SponsorshipSignal(
                "senior-technical-role",
                "The position is a senior or lead technical role.",
                10,
                SponsorshipSignalType.Positive,
                input.JobTitle));
        }

        if (InternationalTeamPattern().IsMatch(text))
        {
            signals.Add(new SponsorshipSignal(
                "international-team",
                "The posting describes an international or multicultural team.",
                10,
                SponsorshipSignalType.Positive,
                ExtractMatch(text, InternationalTeamPattern())));
        }

        if (LocalCandidatesOnlyPattern().IsMatch(text))
        {
            signals.Add(new SponsorshipSignal(
                "local-candidates-preferred",
                "The posting appears to prefer locally based candidates.",
                -20,
                SponsorshipSignalType.Negative,
                ExtractMatch(text, LocalCandidatesOnlyPattern())));
        }

        var score = Math.Clamp(signals.Sum(signal => signal.Score), 0, 100);
        var status = score >= 50
            ? SponsorshipStatus.Likely
            : SponsorshipStatus.Unknown;

        return new SponsorshipAssessment(
            status,
            score,
            signals,
            RequiresManualVerification: true);
    }

    private static SponsorshipAssessment CreateHardResult(
        SponsorshipStatus status,
        IReadOnlyCollection<SponsorshipSignal> signals) =>
        new(
            status,
            100,
            signals,
            RequiresManualVerification: false);

    private static void AddCompanySizeSignal(
        int? employeeCount,
        ICollection<SponsorshipSignal> signals)
    {
        if (employeeCount is null)
            return;

        var points = employeeCount switch
        {
            >= 5000 => 20,
            >= 500 => 15,
            >= 100 => 8,
            >= 50 => 3,
            > 0 => -10,
            _ => 0
        };

        if (points == 0)
            return;

        signals.Add(new SponsorshipSignal(
            "company-size",
            $"The employer has approximately {employeeCount:N0} employees.",
            points,
            points > 0
                ? SponsorshipSignalType.Positive
                : SponsorshipSignalType.Negative,
            employeeCount.Value.ToString()));
    }

    private static string? FindFirst(
        string text,
        IEnumerable<Regex> patterns)
    {
        foreach (var pattern in patterns)
        {
            var match = pattern.Match(text);
            if (match.Success)
                return match.Value;
        }

        return null;
    }

    private static string ExtractMatch(string text, Regex regex)
    {
        var match = regex.Match(text);
        return match.Success ? match.Value : string.Empty;
    }

    private static bool IsSeniorTechnicalRole(string title)
    {
        var value = Normalize(title);
        var senior = value.Contains("senior", StringComparison.Ordinal) ||
                     value.Contains("lead", StringComparison.Ordinal) ||
                     value.Contains("principal", StringComparison.Ordinal) ||
                     value.Contains("staff", StringComparison.Ordinal);

        var technical = value.Contains("developer", StringComparison.Ordinal) ||
                        value.Contains("engineer", StringComparison.Ordinal) ||
                        value.Contains("architect", StringComparison.Ordinal) ||
                        value.Contains("technical", StringComparison.Ordinal);

        return senior && technical;
    }

    private static string Normalize(string value) =>
        Regex.Replace(value ?? string.Empty, @"\s+", " ")
            .Trim()
            .ToLowerInvariant();

    private static IEnumerable<Regex> HardNegativePatterns()
    {
        yield return NoSponsorshipPattern();
        yield return ExistingWorkAuthorizationPattern();
        yield return EligibilityToWorkPattern();
        yield return CitizensOnlyPattern();
        yield return NoImmigrationSupportPattern();
    }

    private static IEnumerable<Regex> HardPositivePatterns()
    {
        yield return VisaSponsorshipAvailablePattern();
        yield return WorkPermitSupportPattern();
        yield return ImmigrationSupportPattern();
    }

    [GeneratedRegex(@"\b(no|not|unable to|cannot|can't|won't|will not)\b.{0,45}\b(visa sponsorship|sponsorship|work permit support)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex NoSponsorshipPattern();

    [GeneratedRegex(@"\b(must|need to|required to)\b.{0,45}\b(already have|possess|hold)\b.{0,45}\b(right to work|work authorization|work permit|authorization to work)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex ExistingWorkAuthorizationPattern();

    [GeneratedRegex(@"\b(must|required to|need to)\b.{0,35}\b(be )?(legally )?(eligible|authorized|authorised) to work\b|\b(unrestricted|existing|valid)\b.{0,25}\b(right to work|work authorization|work authorisation|work permit)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EligibilityToWorkPattern();

    [GeneratedRegex(@"\b(citizens?|permanent residents?|eu\/eea nationals?|uk nationals?)\s+only\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex CitizensOnlyPattern();

    [GeneratedRegex(@"\bwithout\s+(company|employer)?\s*sponsorship\b|\bno\s+immigration\s+(support|assistance)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex NoImmigrationSupportPattern();

    [GeneratedRegex(@"\b(visa sponsorship (is )?(available|provided|offered)|we sponsor visas?|sponsorship available)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex VisaSponsorshipAvailablePattern();

    [GeneratedRegex(@"\b(work permit|work visa)\s+(support|assistance|provided|available)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex WorkPermitSupportPattern();

    [GeneratedRegex(@"\b(immigration|visa)\s+(support|assistance|services)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex ImmigrationSupportPattern();

    [GeneratedRegex(@"\b(relocation package|relocation support|relocation assistance|support with relocation)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex RelocationPattern();

    [GeneratedRegex(@"\b(international|global|multicultural|diverse)\s+(engineering\s+)?team\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex InternationalTeamPattern();

    [GeneratedRegex(@"\b(local candidates?|already based in|currently residing in)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex LocalCandidatesOnlyPattern();
}
