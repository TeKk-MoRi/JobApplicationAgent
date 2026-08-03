using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Common.Results;
using JobAgent.Application.Jobs.Common;
using MediatR;

namespace JobAgent.Application.Jobs.GetJobById;

public sealed record GetJobByIdQuery(Guid Id)
    : IRequest<Result<JobOpportunityResponse>>;

public sealed class GetJobByIdQueryHandler(IJobOpportunityRepository repository)
    : IRequestHandler<GetJobByIdQuery, Result<JobOpportunityResponse>>
{
    public async Task<Result<JobOpportunityResponse>> Handle(
        GetJobByIdQuery request,
        CancellationToken cancellationToken)
    {
        var job = await repository.GetByIdAsync(request.Id, cancellationToken);

        return job is null
            ? Result<JobOpportunityResponse>.NotFound(
                "Job.NotFound",
                $"Job with ID '{request.Id}' was not found.")
            : Result<JobOpportunityResponse>.Success(
                JobOpportunityResponse.FromDomain(job));
    }
}
