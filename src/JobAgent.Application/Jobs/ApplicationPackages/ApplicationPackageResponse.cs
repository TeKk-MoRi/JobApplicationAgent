namespace JobAgent.Application.Jobs.ApplicationPackages;

public sealed record ApplicationPackageResponse(
    Guid JobId,
    DateTimeOffset GeneratedAtUtc,
    string ResumeDocxFileName,
    string ResumePdfFileName,
    string CoverLetterPdfFileName,
    string AnswersFileName,
    string AnalysisFileName,
    string ZipFileName,
    string DownloadUrl);
