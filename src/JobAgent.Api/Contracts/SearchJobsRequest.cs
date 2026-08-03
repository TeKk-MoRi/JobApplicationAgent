using JobAgent.Domain.Jobs;

namespace JobAgent.Api.Contracts;

public sealed record SearchJobsRequest(JobFreshnessWindow FreshnessWindow);
