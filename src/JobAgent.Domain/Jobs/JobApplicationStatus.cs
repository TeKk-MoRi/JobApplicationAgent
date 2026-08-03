namespace JobAgent.Domain.Jobs;

public enum JobApplicationStatus
{
    Discovered = 0,
    Rejected = 1,
    Shortlisted = 2,
    PackagePrepared = 3,
    AppliedByUser = 4,
    Skipped = 5
}
