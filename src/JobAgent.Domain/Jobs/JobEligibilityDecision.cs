namespace JobAgent.Domain.Jobs;

public sealed record JobEligibilityDecision(
    EligibilityStatus Status,
    IReadOnlyCollection<string> Reasons)
{
    public bool CanBeScored =>
        Status is EligibilityStatus.Eligible or EligibilityStatus.NeedsReview;

    public static JobEligibilityDecision Eligible() =>
        new(EligibilityStatus.Eligible, Array.Empty<string>());

    public static JobEligibilityDecision NeedsReview(
        IReadOnlyCollection<string> reasons) =>
        new(EligibilityStatus.NeedsReview, reasons);

    public static JobEligibilityDecision Rejected(
        IReadOnlyCollection<string> reasons) =>
        new(EligibilityStatus.Rejected, reasons);
}
