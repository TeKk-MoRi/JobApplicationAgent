using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Common.Results;
using JobAgent.Application.Jobs.Common;
using JobAgent.Domain.Common;
using MediatR;

namespace JobAgent.Application.Jobs.UpdateApplicationStatus;

public enum ApplicationStatusAction
{
    MarkApplied = 1,
    Skip = 2
}

public sealed record UpdateApplicationStatusCommand(
    Guid JobId,
    ApplicationStatusAction Action)
    : IRequest<Result<JobOpportunityResponse>>;

public sealed class UpdateApplicationStatusCommandHandler(
    IJobOpportunityRepository repository)
    : IRequestHandler<UpdateApplicationStatusCommand, Result<JobOpportunityResponse>>
{
    public async Task<Result<JobOpportunityResponse>> Handle(
        UpdateApplicationStatusCommand request,
        CancellationToken cancellationToken)
    {
        var job = await repository.GetByIdAsync(
            request.JobId,
            cancellationToken);

        if (job is null)
        {
            return Result<JobOpportunityResponse>.NotFound(
                "Job.NotFound",
                "The job was not found.");
        }

        try
        {
            switch (request.Action)
            {
                case ApplicationStatusAction.MarkApplied:
                    job.MarkAppliedByUser();
                    break;

                case ApplicationStatusAction.Skip:
                    job.MarkSkipped();
                    break;

                default:
                    return Result<JobOpportunityResponse>.ValidationFailure(
                        "Job.InvalidStatusAction",
                        "The requested application status action is invalid.");
            }

            await repository.UpsertRangeAsync([job], cancellationToken);

            return Result<JobOpportunityResponse>.Success(
                JobOpportunityResponse.FromDomain(job));
        }
        catch (DomainException exception)
        {
            return Result<JobOpportunityResponse>.Conflict(
                "Job.InvalidStatusTransition",
                exception.Message);
        }
    }
}
