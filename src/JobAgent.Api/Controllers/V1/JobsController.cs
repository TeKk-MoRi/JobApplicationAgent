using JobAgent.Api.Contracts;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Jobs.AnalyzeJob;
using JobAgent.Application.Jobs.GenerateApplicationPackage;
using JobAgent.Application.Jobs.GenerateApplicationPrompt;
using JobAgent.Application.Jobs.GetJobById;
using JobAgent.Application.Jobs.GetJobs;
using JobAgent.Application.Jobs.ImportJob;
using JobAgent.Application.Jobs.SearchJobs;
using JobAgent.Application.Jobs.UpdateApplicationStatus;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace JobAgent.Api.Controllers.V1;

[Route("api/v1/jobs")]
public sealed class JobsController(
    ISender sender,
    IApplicationPackageStore packageStore)
    : BaseController(sender)
{
    [HttpPost("search")]
    public async Task<IActionResult> Search(
        SearchJobsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new SearchJobsCommand(request.FreshnessWindow),
            cancellationToken);

        return OkResult(result);
    }

    [HttpPost("analyze")]
    public async Task<IActionResult> Analyze(
        AnalyzeJobRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new AnalyzeJobCommand(
                request.ExternalId,
                request.Source,
                request.Title,
                request.Company,
                request.Country,
                request.Location,
                request.Description,
                request.ApplyUrl,
                request.PublishedAtUtc,
                request.WorkplaceType,
                request.CompanyEmployeeCount,
                request.CompanyIsInternational,
                request.CompanyCountryCount,
                request.RelocationMentioned,
                request.SalaryText,
                request.SourceSponsorshipStatus,
                request.SourceSponsorshipEvidence,
                request.FreshnessWindow),
            cancellationToken);

        return CreatedResult(
            result,
            nameof(GetById),
            new { id = result.Data?.Id });
    }

    [HttpPost("analyze-and-package")]
    public async Task<IActionResult> AnalyzeAndPackage(
        AnalyzeJobRequest request,
        CancellationToken cancellationToken)
    {
        var analysisResult = await Sender.Send(
            new AnalyzeJobCommand(
                request.ExternalId,
                request.Source,
                request.Title,
                request.Company,
                request.Country,
                request.Location,
                request.Description,
                request.ApplyUrl,
                request.PublishedAtUtc,
                request.WorkplaceType,
                request.CompanyEmployeeCount,
                request.CompanyIsInternational,
                request.CompanyCountryCount,
                request.RelocationMentioned,
                request.SalaryText,
                request.SourceSponsorshipStatus,
                request.SourceSponsorshipEvidence,
                request.FreshnessWindow),
            cancellationToken);

        if (analysisResult.IsFailure)
            return OkResult(analysisResult);

        var packageResult = await Sender.Send(
            new GenerateApplicationPackageCommand(analysisResult.Data!.Id),
            cancellationToken);

        return OkResult(packageResult);
    }

    [HttpPost("import")]
    public async Task<IActionResult> Import(
        ImportJobRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new ImportJobCommand(
                request.ExternalId,
                request.Source,
                request.Title,
                request.Company,
                request.Country,
                request.Location,
                request.Description,
                request.ApplyUrl,
                request.PublishedAtUtc,
                request.WorkplaceType,
                request.SponsorshipStatus,
                request.SponsorshipEvidence,
                request.LanguageRequirement,
                request.SalaryText,
                request.RequiredSkills,
                request.PreferredSkills,
                request.DomainTags,
                request.FreshnessWindow),
            cancellationToken);

        return CreatedResult(
            result,
            nameof(GetById),
            new { id = result.Data?.Id });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new GetJobsQuery(),
            cancellationToken);

        return OkResult(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new GetJobByIdQuery(id),
            cancellationToken);

        return OkResult(result);
    }

    [HttpPost("{id:guid}/package")]
    public async Task<IActionResult> GeneratePackage(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new GenerateApplicationPackageCommand(id),
            cancellationToken);

        return OkResult(result);
    }

    [HttpGet("{id:guid}/package/download")]
    public async Task<IActionResult> DownloadPackage(
        Guid id,
        CancellationToken cancellationToken)
    {
        var package = await packageStore.GetAsync(
            id,
            cancellationToken);

        if (package is null)
            return NotFound();

        return PhysicalFile(
            package.ZipFilePath,
            "application/zip",
            package.ZipFileName);
    }


    [HttpPost("{id:guid}/mark-applied")]
    public async Task<IActionResult> MarkApplied(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new UpdateApplicationStatusCommand(
                id,
                ApplicationStatusAction.MarkApplied),
            cancellationToken);

        return OkResult(result);
    }

    [HttpPost("{id:guid}/skip")]
    public async Task<IActionResult> Skip(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new UpdateApplicationStatusCommand(
                id,
                ApplicationStatusAction.Skip),
            cancellationToken);

        return OkResult(result);
    }

    [HttpPost("{id:guid}/application-prompt")]
    public async Task<IActionResult> GenerateApplicationPrompt(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new GenerateApplicationPromptCommand(id),
            cancellationToken);

        return OkResult(result);
    }
}
