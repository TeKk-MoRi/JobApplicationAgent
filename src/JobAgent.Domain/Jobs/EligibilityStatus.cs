namespace JobAgent.Domain.Jobs;

public enum EligibilityStatus
{
    Pending = 0,
    Eligible = 1,
    NeedsReview = 2,
    Rejected = 3
}
