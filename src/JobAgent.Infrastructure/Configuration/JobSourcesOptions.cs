namespace JobAgent.Infrastructure.Configuration;

public sealed class JobSourcesOptions
{
    public const string SectionName = "JobSources";

    public bool EnableSampleSource { get; init; }
    public ArbeitnowSourceOptions Arbeitnow { get; init; } = new();
}

public sealed class ArbeitnowSourceOptions
{
    public bool Enabled { get; init; } = true;
    public int MaxPagesPerEndpoint { get; init; } = 2;
    public bool IncludeUnfilteredJobs { get; init; } = true;
    public bool IncludeConfirmedSponsorshipSearch { get; init; } = true;
}
