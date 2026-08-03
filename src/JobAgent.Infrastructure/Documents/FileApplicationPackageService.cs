using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Jobs.Common;
using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;
using JobAgent.Infrastructure.Configuration;
using JobAgent.Infrastructure.Serialization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using QuestPDF.Infrastructure;

namespace JobAgent.Infrastructure.Documents;

public sealed class FileApplicationPackageService(
    IOptions<DataFilesOptions> options,
    IHostEnvironment hostEnvironment,
    TimeProvider timeProvider)
    : IApplicationPackageGenerator, IApplicationPackageStore
{
    private const string DescriptorFileName = "package.json";
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ResumeTailoringService _tailoringService = new();
    private readonly OpenXmlResumeDocumentWriter _wordWriter = new();
    private readonly QuestPdfApplicationDocumentWriter _pdfWriter = new();
    private readonly ApplicationTextBuilder _textBuilder = new();

    public async Task<ApplicationPackageDescriptor> GenerateAsync(
        JobOpportunity job,
        CandidateProfile profile,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            QuestPDF.Settings.License = LicenseType.Community;

            var generatedAt = timeProvider.GetUtcNow();
            var packagesRoot = ResolvePath(options.Value.PackagesRootPath);
            var directory = Path.Combine(packagesRoot, job.Id.ToString("N"));

            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);

            Directory.CreateDirectory(directory);
            Directory.CreateDirectory(packagesRoot);

            var company = SafeFilePart(job.Company);
            var role = SafeFilePart(job.Title);
            var person = SafeFilePart(profile.Name);
            var baseName = $"{person}_{company}_{role}";

            var resumeDocxFileName = $"{baseName}_Resume.docx";
            var resumePdfFileName = $"{baseName}_Resume.pdf";
            var coverLetterPdfFileName =
                $"{person}_{company}_Cover_Letter.pdf";
            var answersFileName =
                $"{person}_{company}_Application_Answers.txt";
            var analysisFileName =
                $"{person}_{company}_Job_Analysis.json";
            var zipFileName = $"{baseName}_Application_Package.zip";

            var resumeDocxPath = Path.Combine(directory, resumeDocxFileName);
            var resumePdfPath = Path.Combine(directory, resumePdfFileName);
            var coverLetterPdfPath =
                Path.Combine(directory, coverLetterPdfFileName);
            var answersPath = Path.Combine(directory, answersFileName);
            var analysisPath = Path.Combine(directory, analysisFileName);
            var zipPath = Path.Combine(packagesRoot, zipFileName);

            var tailoredResume = _tailoringService.Build(job, profile);
            _wordWriter.Write(resumeDocxPath, tailoredResume);
            _pdfWriter.WriteResume(resumePdfPath, tailoredResume);

            var coverLetterParagraphs =
                _textBuilder.BuildCoverLetterParagraphs(job, profile);

            _pdfWriter.WriteCoverLetter(
                coverLetterPdfPath,
                job,
                profile,
                coverLetterParagraphs,
                generatedAt);

            await File.WriteAllTextAsync(
                answersPath,
                _textBuilder.BuildApplicationAnswers(job, profile),
                cancellationToken);

            await WriteAnalysisAsync(
                analysisPath,
                job,
                profile,
                cancellationToken);

            var descriptor = new ApplicationPackageDescriptor(
                job.Id,
                generatedAt,
                directory,
                resumeDocxFileName,
                resumePdfFileName,
                coverLetterPdfFileName,
                answersFileName,
                analysisFileName,
                zipFileName,
                zipPath);

            var descriptorPath = Path.Combine(directory, DescriptorFileName);
            await using (var descriptorStream = File.Create(descriptorPath))
            {
                await JsonSerializer.SerializeAsync(
                    descriptorStream,
                    descriptor,
                    JsonDefaults.Options,
                    cancellationToken);
            }

            if (File.Exists(zipPath))
                File.Delete(zipPath);

            ZipFile.CreateFromDirectory(
                directory,
                zipPath,
                CompressionLevel.Optimal,
                includeBaseDirectory: false);

            return descriptor;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<ApplicationPackageDescriptor?> GetAsync(
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var packagesRoot = ResolvePath(options.Value.PackagesRootPath);
        var descriptorPath = Path.Combine(
            packagesRoot,
            jobId.ToString("N"),
            DescriptorFileName);

        if (!File.Exists(descriptorPath))
            return null;

        await using var stream = File.OpenRead(descriptorPath);
        var descriptor = await JsonSerializer.DeserializeAsync<ApplicationPackageDescriptor>(
            stream,
            JsonDefaults.Options,
            cancellationToken);

        if (descriptor is null || !File.Exists(descriptor.ZipFilePath))
            return null;

        return descriptor;
    }

    private async Task WriteAnalysisAsync(
        string path,
        JobOpportunity job,
        CandidateProfile profile,
        CancellationToken cancellationToken)
    {
        var analysis = new
        {
            generatedAtUtc = timeProvider.GetUtcNow(),
            job = JobOpportunityResponse.FromDomain(job),
            resumeSectionOrder = profile.ImmutableResumeSections,
            resumeGuardrails = profile.ResumeGuardrails,
            warning = "Review every generated document before submitting. " +
                      "The application agent does not submit applications."
        };

        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(
            stream,
            analysis,
            JsonDefaults.Options,
            cancellationToken);
    }

    private string ResolvePath(string configuredPath) =>
        Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(hostEnvironment.ContentRootPath, configuredPath);

    private static string SafeFilePart(string value)
    {
        var invalid = new string(Path.GetInvalidFileNameChars());
        var sanitized = Regex.Replace(value, $"[{Regex.Escape(invalid)}]", "_");
        sanitized = Regex.Replace(sanitized, @"\s+", "_");
        sanitized = Regex.Replace(sanitized, @"_+", "_");
        return sanitized.Trim('_');
    }
}
