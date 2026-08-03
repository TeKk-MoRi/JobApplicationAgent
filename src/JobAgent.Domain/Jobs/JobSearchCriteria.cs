namespace JobAgent.Domain.Jobs;

public sealed record JobSearchCriteria(
    IReadOnlyCollection<string> TargetTitles,
    IReadOnlyCollection<string> TargetCountries,
    JobFreshnessWindow FreshnessWindow,
    bool ExcludeRemote,
    bool RequireSponsorshipSupport)
{
    public TimeSpan MaximumAge => FreshnessWindow switch
    {
        JobFreshnessWindow.Past24Hours => TimeSpan.FromHours(24),
        JobFreshnessWindow.Past7Days => TimeSpan.FromDays(7),
        _ => throw new ArgumentOutOfRangeException(nameof(FreshnessWindow))
    };
}
