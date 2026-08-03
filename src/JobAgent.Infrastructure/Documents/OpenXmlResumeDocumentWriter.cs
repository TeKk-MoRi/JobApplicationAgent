using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace JobAgent.Infrastructure.Documents;

internal sealed class OpenXmlResumeDocumentWriter
{
    private const int BulletNumberingId = 1;

    public void Write(string path, TailoredResumeModel model)
    {
        Directory.CreateDirectory(
            Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException("Resume path has no directory."));

        using var document = WordprocessingDocument.Create(
            path,
            WordprocessingDocumentType.Document);

        var mainPart = document.AddMainDocumentPart();
        mainPart.Document = new W.Document(new W.Body());

        AddStyles(mainPart);
        AddNumbering(mainPart);

        var body = mainPart.Document.Body!;

        body.Append(CreateParagraph(model.Name, "Name"));
        body.Append(CreateParagraph(model.ProfessionalTitle, "ProfessionalTitle"));
        body.Append(CreateParagraph(model.ContactLine, "Contact"));

        AppendSectionHeading(body, "PROFESSIONAL SUMMARY");
        body.Append(CreateParagraph(model.Summary, "Normal"));

        AppendSectionHeading(body, "SKILLS");
        foreach (var group in model.SkillGroups)
            body.Append(CreateSkillParagraph(group.Name, group.Skills));

        AppendSectionHeading(body, "PROFESSIONAL EXPERIENCE");
        foreach (var experience in model.Experience)
        {
            body.Append(CreateParagraph(experience.Title, "EntryTitle"));
            body.Append(CreateParagraph(
                $"{experience.Company} {experience.Country} | " +
                $"{experience.StartDate} - {experience.EndDate}",
                "EntryMeta"));

            foreach (var bullet in experience.Bullets)
                body.Append(CreateBulletParagraph(bullet));
        }

        AppendSectionHeading(body, "PROJECTS");
        foreach (var project in model.Projects)
        {
            body.Append(CreateParagraph(project.Name, "EntryTitle"));

            var meta = $"{project.Type} | {project.StartDate} - {project.EndDate}";
            if (!string.IsNullOrWhiteSpace(project.Url))
                meta += $" | {project.Url}";

            body.Append(CreateParagraph(meta, "EntryMeta"));
            body.Append(CreateParagraph(project.Description, "NormalCompact"));

            foreach (var bullet in project.Bullets)
                body.Append(CreateBulletParagraph(bullet));
        }

        AppendSectionHeading(body, "EDUCATION");
        foreach (var education in model.Education)
        {
            body.Append(CreateParagraph(education.Degree, "EntryTitle"));
            body.Append(CreateParagraph(
                $"{education.Institution}, {education.Location} | " +
                education.Graduation,
                "EntryMeta"));
        }

        body.Append(new W.SectionProperties(
            new W.PageSize
            {
                Width = 11906,
                Height = 16838
            },
            new W.PageMargin
            {
                Top = 650,
                Right = 700,
                Bottom = 650,
                Left = 700,
                Header = 360,
                Footer = 360,
                Gutter = 0
            }));

        mainPart.Document.Save();
    }

    private static void AppendSectionHeading(W.Body body, string text) =>
        body.Append(CreateParagraph(text, "SectionHeading"));

    private static W.Paragraph CreateParagraph(
        string text,
        string styleId)
    {
        var paragraph = new W.Paragraph(
            new W.ParagraphProperties(
                new W.ParagraphStyleId { Val = styleId }));

        paragraph.Append(CreateRun(text));
        return paragraph;
    }

    private static W.Paragraph CreateSkillParagraph(
        string groupName,
        IReadOnlyCollection<string> skills)
    {
        var paragraph = new W.Paragraph(
            new W.ParagraphProperties(
                new W.ParagraphStyleId { Val = "NormalCompact" }));

        paragraph.Append(new W.Run(
            new W.RunProperties(new W.Bold()),
            new W.Text($"{groupName}: ")
            {
                Space = SpaceProcessingModeValues.Preserve
            }));

        paragraph.Append(CreateRun(string.Join(" | ", skills)));
        return paragraph;
    }

    private static W.Paragraph CreateBulletParagraph(string text)
    {
        var paragraphProperties = new W.ParagraphProperties(
            new W.ParagraphStyleId { Val = "Bullet" },
            new W.NumberingProperties(
                new W.NumberingLevelReference { Val = 0 },
                new W.NumberingId { Val = BulletNumberingId }));

        return new W.Paragraph(
            paragraphProperties,
            CreateRun(text));
    }

    private static W.Run CreateRun(string text) =>
        new(new W.Text(text)
        {
            Space = SpaceProcessingModeValues.Preserve
        });

    private static void AddStyles(MainDocumentPart mainPart)
    {
        var stylesPart = mainPart.AddNewPart<StyleDefinitionsPart>();
        var styles = new W.Styles();

        styles.Append(CreateParagraphStyle(
            "Normal",
            "Normal",
            fontSizeHalfPoints: "18",
            bold: false,
            before: "0",
            after: "70",
            line: "220"));

        styles.Append(CreateParagraphStyle(
            "NormalCompact",
            "Normal Compact",
            fontSizeHalfPoints: "18",
            bold: false,
            before: "0",
            after: "35",
            line: "210"));

        styles.Append(CreateParagraphStyle(
            "Name",
            "Name",
            fontSizeHalfPoints: "30",
            bold: true,
            before: "0",
            after: "20",
            line: "280",
            alignment: W.JustificationValues.Center));

        styles.Append(CreateParagraphStyle(
            "ProfessionalTitle",
            "Professional Title",
            fontSizeHalfPoints: "21",
            bold: true,
            before: "0",
            after: "20",
            line: "230",
            alignment: W.JustificationValues.Center));

        styles.Append(CreateParagraphStyle(
            "Contact",
            "Contact",
            fontSizeHalfPoints: "17",
            bold: false,
            before: "0",
            after: "90",
            line: "200",
            alignment: W.JustificationValues.Center));

        styles.Append(CreateParagraphStyle(
            "SectionHeading",
            "Section Heading",
            fontSizeHalfPoints: "20",
            bold: true,
            before: "110",
            after: "45",
            line: "220",
            keepWithNext: true));

        styles.Append(CreateParagraphStyle(
            "EntryTitle",
            "Entry Title",
            fontSizeHalfPoints: "19",
            bold: true,
            before: "65",
            after: "10",
            line: "210",
            keepWithNext: true));

        styles.Append(CreateParagraphStyle(
            "EntryMeta",
            "Entry Meta",
            fontSizeHalfPoints: "17",
            bold: false,
            before: "0",
            after: "35",
            line: "195",
            keepWithNext: true));

        styles.Append(CreateParagraphStyle(
            "Bullet",
            "Bullet",
            fontSizeHalfPoints: "18",
            bold: false,
            before: "0",
            after: "30",
            line: "210"));

        stylesPart.Styles = styles;
        stylesPart.Styles.Save();
    }

    private static W.Style CreateParagraphStyle(
        string styleId,
        string styleName,
        string fontSizeHalfPoints,
        bool bold,
        string before,
        string after,
        string line,
        W.JustificationValues? alignment = null,
        bool keepWithNext = false)
    {
        var runProperties = new W.StyleRunProperties(
            new W.RunFonts
            {
                Ascii = "Arial",
                HighAnsi = "Arial",
                ComplexScript = "Arial"
            },
            new W.FontSize { Val = fontSizeHalfPoints },
            new W.FontSizeComplexScript { Val = fontSizeHalfPoints });

        if (bold)
            runProperties.Append(new W.Bold());

        var paragraphProperties = new W.StyleParagraphProperties(
            new W.SpacingBetweenLines
            {
                Before = before,
                After = after,
                Line = line,
                LineRule = W.LineSpacingRuleValues.Auto
            });

        if (alignment.HasValue)
        {
            paragraphProperties.Append(
                new W.Justification { Val = alignment.Value });
        }

        if (keepWithNext)
            paragraphProperties.Append(new W.KeepNext());

        return new W.Style(
            new W.StyleName { Val = styleName },
            new W.BasedOn { Val = "Normal" },
            new W.NextParagraphStyle { Val = "Normal" },
            paragraphProperties,
            runProperties)
        {
            Type = W.StyleValues.Paragraph,
            StyleId = styleId,
            Default = styleId == "Normal"
        };
    }

    private static void AddNumbering(MainDocumentPart mainPart)
    {
        var numberingPart = mainPart.AddNewPart<NumberingDefinitionsPart>();

        var level = new W.Level(
            new W.StartNumberingValue { Val = 1 },
            new W.NumberingFormat { Val = W.NumberFormatValues.Bullet },
            new W.LevelText { Val = "•" },
            new W.LevelJustification { Val = W.LevelJustificationValues.Left },
            new W.PreviousParagraphProperties(
                new W.Indentation
                {
                    Left = "360",
                    Hanging = "180"
                }))
        {
            LevelIndex = 0
        };

        var abstractNumbering = new W.AbstractNum(
            new W.MultiLevelType
            {
                Val = W.MultiLevelValues.SingleLevel
            },
            level)
        {
            AbstractNumberId = BulletNumberingId
        };

        var numberingInstance = new W.NumberingInstance(
            new W.AbstractNumId { Val = BulletNumberingId })
        {
            NumberID = BulletNumberingId
        };

        numberingPart.Numbering = new W.Numbering(
            abstractNumbering,
            numberingInstance);

        numberingPart.Numbering.Save();
    }
}
