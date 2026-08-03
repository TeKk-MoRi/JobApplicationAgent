using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Common.Results;
using JobAgent.Application.Jobs.Common;
using MediatR;

namespace JobAgent.Application.Jobs.GetJobs;

public sealed record GetJobsQuery() : IRequest<Result<IReadOnlyCollection<JobOpportunityResponse>>>;

public sealed class GetJobsQueryHandler(IJobOpportunityRepository repository)
    : IRequestHandler<GetJobsQuery, Result<IReadOnlyCollection<JobOpportunityResponse>>>
{
    public async Task<Result<IReadOnlyCollection<JobOpportunityResponse>>> Handle(
        GetJobsQuery request,
        CancellationToken cancellationToken)
    {
        var jobs = await repository.GetAllAsync(cancellationToken);

        var response = jobs
            .OrderByDescending(job => job.MatchScore?.Total ?? -1)
            .ThenByDescending(job => job.PublishedAtUtc)
            .Select(JobOpportunityResponse.FromDomain)
            .ToArray();

        return Result<IReadOnlyCollection<JobOpportunityResponse>>.Success(response);
    }
}
