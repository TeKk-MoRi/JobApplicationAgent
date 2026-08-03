using FluentAssertions;
using JobAgent.Domain.Jobs;
using JobAgent.Domain.Jobs.Services;

namespace JobAgent.Domain.Tests.Jobs;

public sealed class SponsorshipAssessmentServiceTests
{
    private readonly SponsorshipAssessmentService _service = new();

    [Fact]
    public void Assess_WhenPostingExplicitlyOffersSponsorship_ShouldConfirm()
    {
        var result = _service.Assess(CreateInput(
            "Visa sponsorship is available for the successful candidate."));

        result.Status.Should().Be(SponsorshipStatus.Confirmed);
        result.ConfidenceScore.Should().Be(100);
        result.RequiresManualVerification.Should().BeFalse();
    }

    [Fact]
    public void Assess_WhenPostingRequiresExistingAuthorization_ShouldReject()
    {
        var result = _service.Assess(CreateInput(
            "Candidates must already have the right to work in Germany. " +
            "Relocation support may be available."));

        result.Status.Should().Be(SponsorshipStatus.NotAvailable);
        result.ConfidenceScore.Should().Be(100);
    }

    [Fact]
    public void Assess_WhenLargeInternationalEnglishCompany_ShouldBeLikely()
    {
        var result = _service.Assess(new SponsorshipAssessmentInput(
            "Senior .NET Developer",
            "Join our international engineering team. " +
            "The working language is English.",
            "Germany",
            LanguageRequirement.EnglishOnly,
            CompanyEmployeeCount: 2500,
            CompanyIsInternational: true,
            CompanyCountryCount: 12,
            RelocationMentioned: false));

        result.Status.Should().Be(SponsorshipStatus.Likely);
        result.ConfidenceScore.Should().BeGreaterThanOrEqualTo(50);
        result.RequiresManualVerification.Should().BeTrue();
    }

    [Fact]
    public void Assess_WhenNoUsefulEvidenceExists_ShouldBeUnknown()
    {
        var result = _service.Assess(CreateInput(
            "We are hiring a backend developer to build internal services."));

        result.Status.Should().Be(SponsorshipStatus.Unknown);
        result.RequiresManualVerification.Should().BeTrue();
    }

    private static SponsorshipAssessmentInput CreateInput(string description) =>
        new(
            "Senior .NET Developer",
            description,
            "Germany",
            LanguageRequirement.Unknown,
            CompanyEmployeeCount: null,
            CompanyIsInternational: false,
            CompanyCountryCount: null,
            RelocationMentioned: false);
}
