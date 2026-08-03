using System.Text.Json;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Domain.Jobs;
using JobAgent.Infrastructure.Configuration;
using JobAgent.Infrastructure.Serialization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace JobAgent.Infrastructure.Persistence;

public sealed class JsonFileJobOpportunityRepository(
    IOptions<DataFilesOptions> options,
    IHostEnvironment hostEnvironment)
    : IJobOpportunityRepository
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task UpsertRangeAsync(
        IReadOnlyCollection<JobOpportunity> jobs,
        CancellationToken cancellationToken)
    {
        if (jobs.Count == 0)
            return;

        await _gate.WaitAsync(cancellationToken);

        try
        {
            var stored = await ReadStoredJobsAsync(cancellationToken);
            var byId = stored.ToDictionary(item => item.Id);

            foreach (var job in jobs)
            {
                var duplicate = byId.Values.FirstOrDefault(item =>
                    string.Equals(
                        item.DeduplicationKey,
                        job.DeduplicationKey,
                        StringComparison.OrdinalIgnoreCase));

                if (duplicate is not null && duplicate.Id != job.Id)
                    byId.Remove(duplicate.Id);

                byId[job.Id] = StoredJob.FromDomain(job);
            }

            await WriteStoredJobsAsync(
                byId.Values
                    .OrderByDescending(item => item.PublishedAtUtc)
                    .ToArray(),
                cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<JobOpportunity?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var stored = await ReadStoredJobsAsync(cancellationToken);
            return stored.FirstOrDefault(item => item.Id == id)?.ToDomain();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyCollection<JobOpportunity>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var stored = await ReadStoredJobsAsync(cancellationToken);
            return stored
                .Select(item => item.ToDomain())
                .OrderByDescending(job => job.PublishedAtUtc)
                .ToArray();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<StoredJob>> ReadStoredJobsAsync(
        CancellationToken cancellationToken)
    {
        var path = ResolvePath(options.Value.JobsStorePath);

        if (!File.Exists(path))
            return [];

        await using var stream = File.OpenRead(path);

        return await JsonSerializer.DeserializeAsync<List<StoredJob>>(
                   stream,
                   JsonDefaults.Options,
                   cancellationToken)
               ?? [];
    }

    private async Task WriteStoredJobsAsync(
        IReadOnlyCollection<StoredJob> jobs,
        CancellationToken cancellationToken)
    {
        var path = ResolvePath(options.Value.JobsStorePath);
        var directory = Path.GetDirectoryName(path)
                        ?? throw new InvalidOperationException(
                            "The jobs store path has no directory.");

        Directory.CreateDirectory(directory);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";

        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(
                stream,
                jobs,
                JsonDefaults.Options,
                cancellationToken);
        }

        File.Move(temporaryPath, path, overwrite: true);
    }

    private string ResolvePath(string configuredPath) =>
        Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(hostEnvironment.ContentRootPath, configuredPath);

    public sealed record StoredJob(
        Guid Id,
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
        int SponsorshipConfidenceScore,
        bool SponsorshipRequiresManualVerification,
        string SponsorshipEvidence,
        IReadOnlyCollection<SponsorshipSignal> SponsorshipSignals,
        LanguageRequirement LanguageRequirement,
        string? SalaryText,
        int? CompanyEmployeeCount,
        bool CompanyIsInternational,
        int? CompanyCountryCount,
        IReadOnlyCollection<string> RequiredSkills,
        IReadOnlyCollection<string> PreferredSkills,
        IReadOnlyCollection<string> DomainTags,
        EligibilityStatus EligibilityStatus,
        JobApplicationStatus ApplicationStatus,
        IReadOnlyCollection<string> RejectionReasons,
        JobMatchScore? MatchScore,
        string DeduplicationKey)
    {
        public static StoredJob FromDomain(JobOpportunity job) =>
            new(
                job.Id,
                job.ExternalId,
                job.Source,
                job.Title,
                job.Company,
                job.Country,
                job.Location,
                job.Description,
                job.ApplyUrl,
                job.PublishedAtUtc,
                job.WorkplaceType,
                job.SponsorshipStatus,
                job.SponsorshipConfidenceScore,
                job.SponsorshipRequiresManualVerification,
                job.SponsorshipEvidence,
                job.SponsorshipSignals,
                job.LanguageRequirement,
                job.SalaryText,
                job.CompanyEmployeeCount,
                job.CompanyIsInternational,
                job.CompanyCountryCount,
                job.RequiredSkills,
                job.PreferredSkills,
                job.DomainTags,
                job.EligibilityStatus,
                job.ApplicationStatus,
                job.RejectionReasons,
                job.MatchScore,
                job.DeduplicationKey);

        public JobOpportunity ToDomain() =>
            JobOpportunity.Restore(
                Id,
                ExternalId,
                Source,
                Title,
                Company,
                Country,
                Location,
                Description,
                ApplyUrl,
                PublishedAtUtc,
                WorkplaceType,
                SponsorshipStatus,
                SponsorshipEvidence,
                LanguageRequirement,
                SalaryText,
                RequiredSkills,
                PreferredSkills,
                DomainTags,
                CompanyEmployeeCount,
                CompanyIsInternational,
                CompanyCountryCount,
                SponsorshipConfidenceScore,
                SponsorshipRequiresManualVerification,
                SponsorshipSignals,
                EligibilityStatus,
                ApplicationStatus,
                RejectionReasons,
                MatchScore);
    }
}
