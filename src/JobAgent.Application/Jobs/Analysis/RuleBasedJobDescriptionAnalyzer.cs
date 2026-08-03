using System.Text.RegularExpressions;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;

namespace JobAgent.Application.Jobs.Analysis;

public sealed partial class RuleBasedJobDescriptionAnalyzer : IJobDescriptionAnalyzer
{
    public JobDescriptionAnalysis Analyze(
        string jobTitle,
        string description,
        CandidateProfile profile)
    {
        var normalized = Normalize($"{jobTitle} {description}");
        var required = new List<string>();
        var preferred = new List<string>();

        foreach (var skill in profile.Skills)
        {
            if (skill.Category == ExperienceCategory.Planned)
                continue;

            var terms = new[] { skill.Name }
                .Concat(skill.Aliases)
                .Where(term => !string.IsNullOrWhiteSpace(term))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var matchedTerm = terms.FirstOrDefault(term =>
                ContainsTerm(normalized, Normalize(term)));

            if (matchedTerm is null)
                continue;

            if (AppearsInPreferredContext(normalized, Normalize(matchedTerm)))
                preferred.Add(skill.Name);
            else
                required.Add(skill.Name);
        }

        var domains = profile.Domains
            .Where(domain => ContainsTerm(normalized, Normalize(domain)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var language = DetectLanguageRequirement(normalized);
        var relocationMentioned = RelocationPattern().IsMatch(normalized);

        return new JobDescriptionAnalysis(
            required
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value)
                .ToArray(),
            preferred
                .Except(required, StringComparer.OrdinalIgnoreCase)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value)
                .ToArray(),
            domains,
            language,
            relocationMentioned);
    }

    private static bool AppearsInPreferredContext(
        string text,
        string term)
    {
        var index = text.IndexOf(term, StringComparison.Ordinal);
        if (index < 0)
            return false;

        var start = Math.Max(0, index - 90);
        var length = Math.Min(text.Length - start, term.Length + 180);
        var window = text.Substring(start, length);

        return PreferredContextPattern().IsMatch(window);
    }

    private static LanguageRequirement DetectLanguageRequirement(string text)
    {
        if (LocalLanguageRequiredPattern().IsMatch(text))
            return LanguageRequirement.LocalLanguageRequired;

        if (LocalLanguagePreferredPattern().IsMatch(text))
            return LanguageRequirement.LocalLanguagePreferred;

        if (EnglishPattern().IsMatch(text))
            return LanguageRequirement.EnglishOnly;

        return LanguageRequirement.Unknown;
    }

    private static bool ContainsTerm(string text, string term)
    {
        if (string.IsNullOrWhiteSpace(term))
            return false;

        if (term.Length <= 2 || term.Contains('.', StringComparison.Ordinal))
        {
            return Regex.IsMatch(
                text,
                $@"(?<![a-z0-9]){Regex.Escape(term)}(?![a-z0-9])",
                RegexOptions.IgnoreCase);
        }

        return text.Contains(term, StringComparison.Ordinal);
    }

    private static string Normalize(string value) =>
        Regex.Replace(value ?? string.Empty, @"\s+", " ")
            .Trim()
            .ToLowerInvariant();

    [GeneratedRegex(@"\b(preferred|nice to have|nice-to-have|bonus|a plus|advantageous|desirable)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex PreferredContextPattern();

    [GeneratedRegex(@"\b(german|dutch|finnish|norwegian|french)\b.{0,35}\b(required|mandatory|fluent|c1|c2|native)\b|\b(required|mandatory|fluent|c1|c2|native)\b.{0,35}\b(german|dutch|finnish|norwegian|french)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex LocalLanguageRequiredPattern();

    [GeneratedRegex(@"\b(german|dutch|finnish|norwegian|french)\b.{0,35}\b(preferred|nice to have|advantage|plus)\b|\b(preferred|nice to have|advantage|plus)\b.{0,35}\b(german|dutch|finnish|norwegian|french)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex LocalLanguagePreferredPattern();

    [GeneratedRegex(@"\b(english-speaking|working language is english|business english|fluent english|english required|english language)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EnglishPattern();

    [GeneratedRegex(@"\b(relocation package|relocation support|relocation assistance|support with relocation)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex RelocationPattern();
}
