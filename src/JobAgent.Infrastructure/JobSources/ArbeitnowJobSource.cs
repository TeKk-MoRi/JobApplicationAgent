using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Domain.Jobs;
using JobAgent.Domain.Jobs.Services;
using JobAgent.Infrastructure.Configuration;
using JobAgent.Infrastructure.Serialization;
using Microsoft.Extensions.Options;

namespace JobAgent.Infrastructure.JobSources;

public sealed class ArbeitnowJobSource(
    HttpClient httpClient,
    IOptions<JobSourcesOptions> options,
    ICandidateProfileProvider profileProvider,
    IJobDescriptionAnalyzer descriptionAnalyzer,
    SponsorshipAssessmentService sponsorshipAssessmentService)
    : IJobSource
{
    private static readonly Uri EuropeEndpoint =
        new("https://www.arbeitnow.com/api/job-board-api");

    private static readonly Uri UnitedKingdomEndpoint =
        new("https://www.arbeitnow.co.uk/api/job-board-api");

    public string Name => "Arbeitnow";

    public async Task<IReadOnlyCollection<JobOpportunity>> SearchAsync(
        JobSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var profile = await profileProvider.GetAsync(cancellationToken);
        var discovered = new List<JobOpportunity>();
        var settings = options.Value.Arbeitnow;

        foreach (var endpoint in new[] { EuropeEndpoint, UnitedKingdomEndpoint })
        {
            if (settings.IncludeConfirmedSponsorshipSearch)
            {
                discovered.AddRange(await SearchEndpointAsync(
                    endpoint,
                    sponsorshipConfirmedBySource: true,
                    settings.MaxPagesPerEndpoint,
                    criteria,
                    profile,
                    cancellationToken));
            }

            if (settings.IncludeUnfilteredJobs)
            {
                discovered.AddRange(await SearchEndpointAsync(
                    endpoint,
                    sponsorshipConfirmedBySource: false,
                    settings.MaxPagesPerEndpoint,
                    criteria,
                    profile,
                    cancellationToken));
            }
        }

        return discovered
            .GroupBy(job => job.DeduplicationKey, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(job => job.SponsorshipStatus == SponsorshipStatus.Confirmed)
                .ThenByDescending(job => job.PublishedAtUtc)
                .First())
            .ToArray();
    }

    private async Task<IReadOnlyCollection<JobOpportunity>> SearchEndpointAsync(
        Uri endpoint,
        bool sponsorshipConfirmedBySource,
        int maxPages,
        JobSearchCriteria criteria,
        JobAgent.Domain.Candidates.CandidateProfile profile,
        CancellationToken cancellationToken)
    {
        var result = new List<JobOpportunity>();

        for (var page = 1; page <= Math.Max(1, maxPages); page++)
        {
            var uri = BuildUri(endpoint, page, sponsorshipConfirmedBySource);
            var response = await httpClient.GetFromJsonAsync<ArbeitnowResponse>(
                uri,
                JsonDefaults.Options,
                cancellationToken);

            if (response?.Data is null || response.Data.Count == 0)
                break;

            foreach (var item in response.Data)
            {
                var country = ResolveCountry(
                    item.Location,
                    endpoint == UnitedKingdomEndpoint,
                    criteria.TargetCountries);

                if (country is null)
                    continue;

                var description = CleanHtml(item.Description);
                if (string.IsNullOrWhiteSpace(description))
                    continue;

                var analysis = descriptionAnalyzer.Analyze(
                    item.Title,
                    description,
                    profile);

                SponsorshipStatus? sourceStatus = sponsorshipConfirmedBySource
                    ? SponsorshipStatus.Confirmed
                    : null;

                var sourceEvidence = sponsorshipConfirmedBySource
                    ? "The job was returned by Arbeitnow's visa_sponsorship=true search."
                    : null;

                var sponsorship = sponsorshipAssessmentService.Assess(
                    new SponsorshipAssessmentInput(
                        item.Title,
                        description,
                        country,
                        analysis.LanguageRequirement,
                        CompanyEmployeeCount: null,
                        CompanyIsInternational: false,
                        CompanyCountryCount: null,
                        analysis.RelocationMentioned,
                        sourceStatus,
                        sourceEvidence));

                result.Add(JobOpportunity.Create(
                    item.Slug,
                    Name,
                    item.Title,
                    item.CompanyName,
                    country,
                    item.Location,
                    description,
                    item.Url,
                    ParseCreatedAt(item.CreatedAt),
                    item.Remote ? WorkplaceType.Remote : WorkplaceType.Unknown,
                    sponsorship.Status,
                    sponsorship.EvidenceSummary,
                    analysis.LanguageRequirement,
                    salaryText: null,
                    analysis.RequiredSkills,
                    analysis.PreferredSkills,
                    analysis.DomainTags,
                    sponsorshipConfidenceScore: sponsorship.ConfidenceScore,
                    sponsorshipRequiresManualVerification:
                    sponsorship.RequiresManualVerification,
                    sponsorshipSignals: sponsorship.Signals));
            }

            if (response.Links?.Next is null)
                break;
        }

        return result;
    }

    private static Uri BuildUri(
        Uri endpoint,
        int page,
        bool sponsorshipConfirmedBySource)
    {
        var query = $"page={page}";
        if (sponsorshipConfirmedBySource)
            query += "&visa_sponsorship=true";

        return new UriBuilder(endpoint) { Query = query }.Uri;
    }

    private static DateTimeOffset ParseCreatedAt(long createdAt)
    {
        if (createdAt <= 0)
            return DateTimeOffset.UtcNow;

        return createdAt > 10_000_000_000
            ? DateTimeOffset.FromUnixTimeMilliseconds(createdAt)
            : DateTimeOffset.FromUnixTimeSeconds(createdAt);
    }

    private static string CleanHtml(string html)
    {
        var withoutTags = Regex.Replace(
            html ?? string.Empty,
            "<[^>]+>",
            " ",
            RegexOptions.Singleline);

        return Regex.Replace(
                WebUtility.HtmlDecode(withoutTags),
                @"\s+",
                " ")
            .Trim();
    }

    private static string? ResolveCountry(
        string location,
        bool isUnitedKingdomEndpoint,
        IReadOnlyCollection<string> targetCountries)
    {
        var normalized = location.ToLowerInvariant();

        foreach (var target in targetCountries)
        {
            var aliases = CountryAliases(target);
            if (aliases.Any(alias =>
                    normalized.Contains(alias, StringComparison.OrdinalIgnoreCase)))
            {
                return CanonicalCountry(target);
            }
        }

        var cityCountry = CityCountryMappings.FirstOrDefault(pair =>
            pair.Cities.Any(city =>
                normalized.Contains(city, StringComparison.OrdinalIgnoreCase)));

        if (cityCountry is not null &&
            targetCountries.Any(target =>
                string.Equals(
                    CanonicalCountry(target),
                    cityCountry.Country,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return cityCountry.Country;
        }

        if (isUnitedKingdomEndpoint &&
            targetCountries.Any(target =>
                CanonicalCountry(target) == "United Kingdom"))
        {
            return "United Kingdom";
        }

        return null;
    }

    private static string CanonicalCountry(string country) =>
        country.Trim().ToLowerInvariant() switch
        {
            "uk" => "United Kingdom",
            "the netherlands" => "Netherlands",
            _ => country.Trim()
        };

    private static IReadOnlyCollection<string> CountryAliases(string country) =>
        CanonicalCountry(country) switch
        {
            "United Kingdom" => ["united kingdom", "uk", "england", "scotland", "wales"],
            "Netherlands" => ["netherlands", "the netherlands", "holland"],
            "Germany" => ["germany", "deutschland"],
            "Finland" => ["finland"],
            "Norway" => ["norway"],
            "Canada" => ["canada"],
            _ => [country.ToLowerInvariant()]
        };

    private static readonly IReadOnlyCollection<CityCountryMapping> CityCountryMappings =
    [
        new("Germany",
            ["berlin", "munich", "münchen", "hamburg", "frankfurt", "cologne", "köln", "düsseldorf", "stuttgart"]),
        new("Netherlands", ["amsterdam", "rotterdam", "utrecht", "eindhoven", "the hague", "den haag"]),
        new("Finland", ["helsinki", "espoo", "tampere", "turku"]),
        new("Norway", ["oslo", "bergen", "trondheim", "stavanger"]),
        new("United Kingdom", ["london", "manchester", "birmingham", "edinburgh", "glasgow", "bristol", "leeds"])
    ];

    private sealed record CityCountryMapping(
        string Country,
        IReadOnlyCollection<string> Cities);

    private sealed record ArbeitnowResponse(
        IReadOnlyCollection<ArbeitnowJob> Data,
        ArbeitnowLinks? Links);

    private sealed record ArbeitnowLinks(
        string? First,
        string? Last,
        string? Prev,
        string? Next);

    private sealed record ArbeitnowJob(
        string Slug,
        [property: JsonPropertyName("company_name")]
        string CompanyName,
        string Title,
        string Description,
        bool Remote,
        string Url,
        IReadOnlyCollection<string> Tags,
        [property: JsonPropertyName("job_types")]
        IReadOnlyCollection<string> JobTypes,
        string Location,
        [property: JsonPropertyName("created_at")]
        long CreatedAt);
}