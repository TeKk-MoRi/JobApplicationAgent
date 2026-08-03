using FluentAssertions;
using JobAgent.Domain.Jobs;
using JobAgent.Domain.Jobs.Services;

namespace JobAgent.Domain.Tests.Jobs;

public sealed class JobEligibilityPolicyTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 8, 3, 10, 0, 0, TimeSpan.Zero);

    private readonly JobEligibilityPolicy _policy = new();

    [Theory]
    [InlineData(SponsorshipStatus.Confirmed)]
    [InlineData(SponsorshipStatus.Likely)]
    public void Evaluate_WhenSponsorshipIsPossible_ShouldBeEligible(
        SponsorshipStatus sponsorshipStatus)
    {
        var job = CreateJob(
            WorkplaceType.Hybrid,
            sponsorshipStatus,
            Now.AddHours(-2));

        var result = _policy.Evaluate(
            job,
            CreateCriteria(),
            Now);

        result.Status.Should().Be(EligibilityStatus.Eligible);
        result.Reasons.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_WhenSponsorshipIsUnknown_ShouldNeedReview()
    {
        var job = CreateJob(
            WorkplaceType.Hybrid,
            SponsorshipStatus.Unknown,
            Now.AddHours(-2));

        var result = _policy.Evaluate(
            job,
            CreateCriteria(),
            Now);

        result.Status.Should().Be(EligibilityStatus.NeedsReview);
        result.Reasons.Should().Contain(reason =>
            reason.Contains(
                "does not state",
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Evaluate_WhenSponsorshipIsUnavailable_ShouldReject()
    {
        var job = CreateJob(
            WorkplaceType.Hybrid,
            SponsorshipStatus.NotAvailable,
            Now.AddHours(-2));

        var result = _policy.Evaluate(
            job,
            CreateCriteria(),
            Now);

        result.Status.Should().Be(EligibilityStatus.Rejected);
        result.Reasons.Should().Contain(reason =>
            reason.Contains(
                "unavailable",
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Evaluate_WhenJobIsRemoteOnly_ShouldReject()
    {
        var job = CreateJob(
            WorkplaceType.Remote,
            SponsorshipStatus.Confirmed,
            Now.AddHours(-2));

        var result = _policy.Evaluate(
            job,
            CreateCriteria(),
            Now);

        result.Status.Should().Be(EligibilityStatus.Rejected);
        result.Reasons.Should().Contain(reason =>
            reason.Contains(
                "Remote-only",
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Evaluate_WhenJobIsOlderThanWindow_ShouldReject()
    {
        var job = CreateJob(
            WorkplaceType.OnSite,
            SponsorshipStatus.Confirmed,
            Now.AddHours(-25));

        var result = _policy.Evaluate(
            job,
            CreateCriteria(),
            Now);

        result.Status.Should().Be(EligibilityStatus.Rejected);
        result.Reasons.Should().Contain(reason =>
            reason.Contains(
                "older",
                StringComparison.OrdinalIgnoreCase));
    }

    private static JobSearchCriteria CreateCriteria() =>
        new(
            ["Senior .NET Developer"],
            ["Netherlands"],
            JobFreshnessWindow.Past24Hours,
            ExcludeRemote: true,
            RequireSponsorshipSupport: true);

    private static JobOpportunity CreateJob(
        WorkplaceType workplaceType,
        SponsorshipStatus sponsorshipStatus,
        DateTimeOffset publishedAt) =>
        JobOpportunity.Create(
            "job-1",
            "Test source",
            "Senior .NET Developer",
            "Test Company",
            "Netherlands",
            "Amsterdam",
            "A relevant .NET role.",
            "https://example.com/jobs/1",
            publishedAt,
            workplaceType,
            sponsorshipStatus,
            sponsorshipStatus == SponsorshipStatus.Confirmed
                ? "The posting explicitly confirms sponsorship."
                : string.Empty,
            LanguageRequirement.EnglishOnly,
            null,
            ["C#", ".NET"]);
}
