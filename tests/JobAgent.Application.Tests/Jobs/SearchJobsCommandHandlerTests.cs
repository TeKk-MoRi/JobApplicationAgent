using FluentAssertions;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Jobs.Common;
using JobAgent.Application.Jobs.SearchJobs;
using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;
using JobAgent.Domain.Jobs.Services;
using Moq;

namespace JobAgent.Application.Tests.Jobs;

public sealed class SearchJobsCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldDeduplicateEvaluateAndPersistJobs()
    {
        var now = new DateTimeOffset(2026, 8, 3, 10, 0, 0, TimeSpan.Zero);
        var job = CreateEligibleJob(now.AddHours(-3));
        var duplicate = CreateEligibleJob(now.AddHours(-2));

        var source = new Mock<IJobSource>();
        source.SetupGet(item => item.Name).Returns("Test source");
        source
            .Setup(item => item.SearchAsync(
                It.IsAny<JobSearchCriteria>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([job, duplicate]);

        var repository = new Mock<IJobOpportunityRepository>();
        IReadOnlyCollection<JobOpportunity>? savedJobs = null;
        repository
            .Setup(item => item.UpsertRangeAsync(
                It.IsAny<IReadOnlyCollection<JobOpportunity>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyCollection<JobOpportunity>, CancellationToken>(
                (jobs, _) => savedJobs = jobs)
            .Returns(Task.CompletedTask);

        var profileProvider = new Mock<ICandidateProfileProvider>();
        profileProvider
            .Setup(item => item.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateProfile());

        var evaluationService = new JobEvaluationService(
            new JobEligibilityPolicy(),
            new JobMatchScoreCalculator());

        var handler = new SearchJobsCommandHandler(
            [source.Object],
            repository.Object,
            profileProvider.Object,
            evaluationService,
            new FixedTimeProvider(now));

        var result = await handler.Handle(
            new SearchJobsCommand(JobFreshnessWindow.Past24Hours),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.JobsDiscovered.Should().Be(2);
        result.Data.JobsAfterDeduplication.Should().Be(1);
        result.Data.Shortlisted.Should().Be(1);
        savedJobs.Should().ContainSingle();
        savedJobs!.Single().ApplicationStatus.Should().Be(JobApplicationStatus.Shortlisted);
    }

    private static CandidateProfile CreateProfile() =>
        new()
        {
            TargetTitles = ["Senior .NET Developer"],
            TargetCountries = ["Netherlands"],
            Domains = ["logistics"],
            Skills =
            [
                new SkillEvidence { Name = "C#", Category = ExperienceCategory.Professional },
                new SkillEvidence { Name = ".NET", Category = ExperienceCategory.Professional }
            ]
        };

    private static JobOpportunity CreateEligibleJob(DateTimeOffset publishedAt) =>
        JobOpportunity.Create(
            "same-external-id",
            "Test source",
            "Senior .NET Developer",
            "Test Company",
            "Netherlands",
            "Amsterdam",
            "Build a logistics backend using C# and .NET.",
            "https://example.com/jobs/1",
            publishedAt,
            WorkplaceType.Hybrid,
            SponsorshipStatus.Confirmed,
            "Visa sponsorship is explicitly available.",
            LanguageRequirement.EnglishOnly,
            "€80,000",
            ["C#", ".NET"],
            [],
            ["logistics"]);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
