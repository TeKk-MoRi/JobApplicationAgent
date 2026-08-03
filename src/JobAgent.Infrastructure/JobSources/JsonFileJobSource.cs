using System.Text.Json;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Domain.Jobs;
using JobAgent.Infrastructure.Configuration;
using JobAgent.Infrastructure.Serialization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace JobAgent.Infrastructure.JobSources;

public sealed class JsonFileJobSource(
    IOptions<DataFilesOptions> options,
    IHostEnvironment hostEnvironment,
    TimeProvider timeProvider)
    : IJobSource
{
    public string Name => "Sample JSON source";

    public async Task<IReadOnlyCollection<JobOpportunity>> SearchAsync(
        JobSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var path = ResolvePath(options.Value.SampleJobsPath);
        await using var stream = File.OpenRead(path);

        var items = await JsonSerializer.DeserializeAsync<List<SampleJobItem>>(
            stream,
            JsonDefaults.Options,
            cancellationToken)
            ?? [];

        var now = timeProvider.GetUtcNow();

        return items
            .Select(item => JobOpportunity.Create(
                item.ExternalId,
                item.Source,
                item.Title,
                item.Company,
                item.Country,
                item.Location,
                item.Description,
                item.ApplyUrl,
                now.AddHours(-item.PublishedHoursAgo),
                item.WorkplaceType,
                item.SponsorshipStatus,
                item.SponsorshipEvidence,
                item.LanguageRequirement,
                item.SalaryText,
                item.RequiredSkills,
                item.PreferredSkills,
                item.DomainTags))
            .ToArray();
    }

    private string ResolvePath(string configuredPath) =>
        Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(hostEnvironment.ContentRootPath, configuredPath);

    private sealed class SampleJobItem
    {
        public string ExternalId { get; init; } = string.Empty;
        public string Source { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Company { get; init; } = string.Empty;
        public string Country { get; init; } = string.Empty;
        public string Location { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string ApplyUrl { get; init; } = string.Empty;
        public int PublishedHoursAgo { get; init; }
        public WorkplaceType WorkplaceType { get; init; }
        public SponsorshipStatus SponsorshipStatus { get; init; }
        public string SponsorshipEvidence { get; init; } = string.Empty;
        public LanguageRequirement LanguageRequirement { get; init; }
        public string? SalaryText { get; init; }
        public List<string> RequiredSkills { get; init; } = [];
        public List<string> PreferredSkills { get; init; } = [];
        public List<string> DomainTags { get; init; } = [];
    }
}
