using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Common.Results;
using JobAgent.Domain.Common;
using JobAgent.Domain.Jobs;
using MediatR;

namespace JobAgent.Application.Jobs.GenerateApplicationPrompt;

public sealed record GenerateApplicationPromptCommand(Guid JobId)
    : IRequest<Result<ApplicationPromptResponse>>;

public sealed record ApplicationPromptResponse(
    Guid JobId,
    string ApplyUrl,
    string Prompt,
    IReadOnlyCollection<string> Guardrails);

public sealed class GenerateApplicationPromptCommandHandler(
    IJobOpportunityRepository repository,
    ICandidateProfileProvider candidateProfileProvider,
    IApplicationPromptBuilder promptBuilder)
    : IRequestHandler<GenerateApplicationPromptCommand, Result<ApplicationPromptResponse>>
{
    public async Task<Result<ApplicationPromptResponse>> Handle(
        GenerateApplicationPromptCommand request,
        CancellationToken cancellationToken)
    {
        var job = await repository.GetByIdAsync(request.JobId, cancellationToken);

        if (job is null)
        {
            return Result<ApplicationPromptResponse>.NotFound(
                "Job.NotFound",
                $"Job with ID '{request.JobId}' was not found.");
        }

        if (job.ApplicationStatus is not (
                JobApplicationStatus.Shortlisted or
                JobApplicationStatus.PackagePrepared))
        {
            return Result<ApplicationPromptResponse>.Conflict(
                "Job.NotShortlisted",
                "An application prompt can only be prepared for a shortlisted job.");
        }

        var profile = await candidateProfileProvider.GetAsync(cancellationToken);
        var prompt = promptBuilder.Build(profile, job);

        try
        {
            job.MarkPackagePrepared();
        }
        catch (DomainException exception)
        {
            return Result<ApplicationPromptResponse>.Conflict(
                "Job.PackageStateInvalid",
                exception.Message);
        }

        await repository.UpsertRangeAsync([job], cancellationToken);

        var response = new ApplicationPromptResponse(
            job.Id,
            job.ApplyUrl,
            prompt,
            profile.ResumeGuardrails);

        return Result<ApplicationPromptResponse>.Success(response);
    }
}
