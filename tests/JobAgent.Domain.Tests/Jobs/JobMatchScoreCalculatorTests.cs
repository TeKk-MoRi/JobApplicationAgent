using FluentAssertions;
using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;
using JobAgent.Domain.Jobs.Services;

namespace JobAgent.Domain.Tests.Jobs;

public sealed class JobMatchScoreCalculatorTests
{
    private readonly JobMatchScoreCalculator _calculator = new();

    [Fact]
    public void Calculate_WhenSkillsAndContextMatch_ShouldReturnExcellentScore()
    {
        var profile = new CandidateProfile
        {
            TargetTitles = ["Senior .NET Developer"],
            TargetCountries = ["Netherlands"],
            Domains = ["logistics", "financial"],
            Skills =
            [
                new SkillEvidence { Name = "C#", Category = ExperienceCategory.Professional },
                new SkillEvidence { Name = ".NET", Category = ExperienceCategory.Professional },
                new SkillEvidence { Name = "PostgreSQL", Category = ExperienceCategory.Professional },
                new SkillEvidence { Name = "RabbitMQ", Category = ExperienceCategory.Professional }
            ]
        };

        var job = JobOpportunity.Create(
            "job-1",
            "Test source",
            "Senior .NET Developer",
            "Test Company",
            "Netherlands",
            "Amsterdam",
            "A logistics and financial platform.",
            "https://example.com/jobs/1",
            DateTimeOffset.UtcNow,
            WorkplaceType.Hybrid,
            SponsorshipStatus.Confirmed,
            "Visa sponsorship provided.",
            LanguageRequirement.EnglishOnly,
            "€80,000",
            ["C#", ".NET", "PostgreSQL"],
            ["RabbitMQ"],
            ["logistics", "financial"]);

        var result = _calculator.Calculate(profile, job);

        result.Total.Should().BeGreaterThanOrEqualTo(80m);
        result.Classification.Should().Be(MatchClassification.Excellent);
        result.MissingRequiredSkills.Should().BeEmpty();
    }

    [Fact]
    public void Calculate_DoesNotCountPlannedSkillsAsAvailable()
    {
        var profile = new CandidateProfile
        {
            TargetTitles = ["Senior .NET Developer"],
            TargetCountries = ["Germany"],
            Skills =
            [
                new SkillEvidence
                {
                    Name = "Kubernetes",
                    Category = ExperienceCategory.Planned
                }
            ]
        };

        var job = JobOpportunity.Create(
            "job-2",
            "Test source",
            "Senior .NET Developer",
            "Test Company",
            "Germany",
            "Berlin",
            "Kubernetes is required.",
            "https://example.com/jobs/2",
            DateTimeOffset.UtcNow,
            WorkplaceType.Hybrid,
            SponsorshipStatus.Confirmed,
            "Visa sponsorship provided.",
            LanguageRequirement.EnglishOnly,
            null,
            ["Kubernetes"]);

        var result = _calculator.Calculate(profile, job);

        result.MissingRequiredSkills.Should().Contain("Kubernetes");
        result.MatchedSkills.Should().NotContain("Kubernetes");
    }
}
