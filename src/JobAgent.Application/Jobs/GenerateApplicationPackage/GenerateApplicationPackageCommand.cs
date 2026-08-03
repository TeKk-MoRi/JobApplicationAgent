using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Common.Results;
using JobAgent.Application.Jobs.ApplicationPackages;
using JobAgent.Domain.Common;
using JobAgent.Domain.Jobs;
using MediatR;

namespace JobAgent.Application.Jobs.GenerateApplicationPackage;

public sealed record GenerateApplicationPackageCommand(Guid JobId)
    : IRequest<Result<ApplicationPackageResponse>>;

public sealed class GenerateApplicationPackageCommandHandler(
    IJobOpportunityRepository repository,
    ICandidateProfileProvider candidateProfileProvider,
    IApplicationPackageGenerator packageGenerator)
    : IRequestHandler<GenerateApplicationPackageCommand, Result<ApplicationPackageResponse>>
{
    public async Task<Result<ApplicationPackageResponse>> Handle(
        GenerateApplicationPackageCommand request,
        CancellationToken cancellationToken)
    {
        var job = await repository.GetByIdAsync(
            request.JobId,
            cancellationToken);

        if (job is null)
        {
            return Result<ApplicationPackageResponse>.NotFound(
                "Job.NotFound",
                "The job was not found.");
        }

        if (job.ApplicationStatus == JobApplicationStatus.Rejected)
        {
            return Result<ApplicationPackageResponse>.Conflict(
                "Job.Rejected",
                "An application package cannot be generated for a rejected job.");
        }

        try
        {
            var profile = await candidateProfileProvider.GetAsync(cancellationToken);
            var descriptor = await packageGenerator.GenerateAsync(
                job,
                profile,
                cancellationToken);

            job.MarkPackagePrepared();
            await repository.UpsertRangeAsync([job], cancellationToken);

            return Result<ApplicationPackageResponse>.Success(
                new ApplicationPackageResponse(
                    descriptor.JobId,
                    descriptor.GeneratedAtUtc,
                    descriptor.ResumeDocxFileName,
                    descriptor.ResumePdfFileName,
                    descriptor.CoverLetterPdfFileName,
                    descriptor.AnswersFileName,
                    descriptor.AnalysisFileName,
                    descriptor.ZipFileName,
                    $"/api/v1/jobs/{descriptor.JobId}/package/download"));
        }
        catch (DomainException exception)
        {
            return Result<ApplicationPackageResponse>.Conflict(
                "Package.InvalidState",
                exception.Message);
        }
    }
}
