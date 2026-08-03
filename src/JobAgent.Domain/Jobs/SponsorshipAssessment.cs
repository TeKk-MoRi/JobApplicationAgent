namespace JobAgent.Domain.Jobs;

public sealed record SponsorshipAssessment(
    SponsorshipStatus Status,
    int ConfidenceScore,
    IReadOnlyCollection<SponsorshipSignal> Signals,
    bool RequiresManualVerification)
{
    public string EvidenceSummary => Signals.Count == 0
        ? "No sponsorship evidence was found."
        : string.Join(" | ", Signals.Select(signal => signal.Description));
}
