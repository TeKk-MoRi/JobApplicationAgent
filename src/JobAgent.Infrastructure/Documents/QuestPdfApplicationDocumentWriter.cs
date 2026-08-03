using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestDocument = QuestPDF.Fluent.Document;

namespace JobAgent.Infrastructure.Documents;

internal sealed class QuestPdfApplicationDocumentWriter
{
    public void WriteResume(
        string path,
        TailoredResumeModel model)
    {
        Directory.CreateDirectory(
            Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException("Resume PDF path has no directory."));

        QuestDocument.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(style => style.FontSize(8.8f));

                page.Content().Column(column =>
                {
                    column.Spacing(2);

                    column.Item()
                        .AlignCenter()
                        .Text(model.Name)
                        .Bold()
                        .FontSize(16);

                    column.Item()
                        .AlignCenter()
                        .Text(model.ProfessionalTitle)
                        .Bold()
                        .FontSize(10.5f);

                    column.Item()
                        .AlignCenter()
                        .PaddingBottom(4)
                        .Text(model.ContactLine)
                        .FontSize(7.8f);

                    AddSectionHeading(column, "PROFESSIONAL SUMMARY");
                    column.Item().Text(model.Summary);

                    AddSectionHeading(column, "SKILLS");
                    foreach (var group in model.SkillGroups)
                    {
                        column.Item().Text(text =>
                        {
                            text.Span($"{group.Name}: ").Bold();
                            text.Span(string.Join(" | ", group.Skills));
                        });
                    }

                    AddSectionHeading(column, "PROFESSIONAL EXPERIENCE");
                    foreach (var experience in model.Experience)
                    {
                        AddEntryHeader(
                            column,
                            experience.Title,
                            $"{experience.Company} {experience.Country} | " +
                            $"{experience.StartDate} - {experience.EndDate}");

                        foreach (var bullet in experience.Bullets)
                            AddBullet(column, bullet);
                    }

                    AddSectionHeading(column, "PROJECTS");
                    foreach (var project in model.Projects)
                    {
                        var meta =
                            $"{project.Type} | {project.StartDate} - {project.EndDate}";

                        if (!string.IsNullOrWhiteSpace(project.Url))
                            meta += $" | {project.Url}";

                        AddEntryHeader(column, project.Name, meta);
                        column.Item().Text(project.Description);

                        foreach (var bullet in project.Bullets)
                            AddBullet(column, bullet);
                    }

                    AddSectionHeading(column, "EDUCATION");
                    foreach (var education in model.Education)
                    {
                        AddEntryHeader(
                            column,
                            education.Degree,
                            $"{education.Institution}, {education.Location} | " +
                            education.Graduation);
                    }
                });

                page.Footer()
                    .DefaultTextStyle(style => style.FontSize(7))
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                    });
            });
        }).GeneratePdf(path);
    }

    public void WriteCoverLetter(
        string path,
        JobOpportunity job,
        CandidateProfile profile,
        IReadOnlyCollection<string> paragraphs,
        DateTimeOffset generatedAtUtc)
    {
        Directory.CreateDirectory(
            Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException(
                "Cover-letter PDF path has no directory."));

        QuestDocument.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(50);
                page.DefaultTextStyle(style => style.FontSize(10.5f));

                page.Content().Column(column =>
                {
                    column.Spacing(10);

                    column.Item()
                        .Text(profile.Name)
                        .Bold()
                        .FontSize(16);

                    column.Item().Text(profile.ProfessionalTitle).Bold();
                    column.Item().Text(
                        $"{profile.Contact.Email} | {profile.Contact.LinkedIn} | " +
                        $"{profile.Contact.GitHub}");

                    column.Item().PaddingTop(8).Text(
                        generatedAtUtc.ToString("MMMM d, yyyy"));

                    column.Item().Text(job.Company).Bold();
                    column.Item().Text($"Re: {job.Title} - {job.Location}");

                    foreach (var paragraph in paragraphs)
                    {
                        if (paragraph is "Sincerely," ||
                            paragraph == profile.Name)
                        {
                            column.Item().PaddingTop(4).Text(paragraph);
                        }
                        else
                        {
                            column.Item()
                                .Text(paragraph)
                                .LineHeight(1.35f);
                        }
                    }
                });

                page.Footer()
                    .AlignCenter()
                    .Text("Generated for manual review - not automatically submitted")
                    .FontSize(7)
                    .FontColor(Colors.Grey.Darken1);
            });
        }).GeneratePdf(path);
    }

    private static void AddSectionHeading(
        ColumnDescriptor column,
        string heading)
    {
        column.Item()
            .PaddingTop(5)
            .PaddingBottom(1)
            .BorderBottom(0.7f)
            .Text(heading)
            .Bold()
            .FontSize(9.5f);
    }

    private static void AddEntryHeader(
        ColumnDescriptor column,
        string title,
        string metadata)
    {
        column.Item().PaddingTop(2).Text(title).Bold().FontSize(9.3f);
        column.Item().Text(metadata).FontSize(8.2f);
    }

    private static void AddBullet(
        ColumnDescriptor column,
        string bullet)
    {
        column.Item().Row(row =>
        {
            row.ConstantItem(10).Text("•");
            row.RelativeItem().Text(bullet).FontSize(8.5f);
        });
    }
}
