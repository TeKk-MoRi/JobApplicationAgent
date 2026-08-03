namespace JobAgent.Application.Common.Interfaces;

public sealed record ApplicationPackageDescriptor(
    Guid JobId,
    DateTimeOffset GeneratedAtUtc,
    string DirectoryPath,
    string ResumeDocxFileName,
    string ResumePdfFileName,
    string CoverLetterPdfFileName,
    string AnswersFileName,
    string AnalysisFileName,
    string ZipFileName,
    string ZipFilePath);
