using System.Text;
using System.Text.Json;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;
using JobAgent.Infrastructure.Serialization;

namespace JobAgent.Infrastructure.Documents;

public sealed class ApplicationPromptBuilder : IApplicationPromptBuilder
{
    public string Build(CandidateProfile profile, JobOpportunity job)
    {
        var profileJson = JsonSerializer.Serialize(profile, JsonDefaults.Options);

        var builder = new StringBuilder();
        builder.AppendLine("Create a job-application package using only the evidence below.");
        builder.AppendLine();
        builder.AppendLine("NON-NEGOTIABLE RULES:");
        builder.AppendLine("- Do not invent skills, employers, dates, metrics, responsibilities, or professional experience.");
        builder.AppendLine("- Treat Azure and Terraform as project/learning experience, not professional experience.");
        builder.AppendLine("- Treat Angular as learning unless stronger evidence is explicitly present.");
        builder.AppendLine("- Keep the resume structure and reading order exactly as listed in immutableResumeSections.");
        builder.AppendLine("- Preserve ATS readability and real bullet points.");
        builder.AppendLine("- Do not submit or claim to submit the application.");
        builder.AppendLine();
        builder.AppendLine("OUTPUT:");
        builder.AppendLine("1. Tailored resume content, section by section, without changing the structure.");
        builder.AppendLine("2. A concise, specific cover letter suitable for PDF generation.");
        builder.AppendLine("3. Suggested answers for sponsorship, relocation, notice period, salary expectations, and motivation questions.");
        builder.AppendLine("4. A truthfulness audit listing every changed emphasis and its supporting evidence.");
        builder.AppendLine("5. A missing-skills list that must not be inserted into the resume.");
        builder.AppendLine();
        builder.AppendLine("CANDIDATE PROFILE JSON:");
        builder.AppendLine(profileJson);
        builder.AppendLine();
        builder.AppendLine("JOB:");
        builder.AppendLine($"Title: {job.Title}");
        builder.AppendLine($"Company: {job.Company}");
        builder.AppendLine($"Country: {job.Country}");
        builder.AppendLine($"Location: {job.Location}");
        builder.AppendLine($"Workplace type: {job.WorkplaceType}");
        builder.AppendLine($"Sponsorship: {job.SponsorshipStatus}");
        builder.AppendLine($"Sponsorship evidence: {job.SponsorshipEvidence}");
        builder.AppendLine($"Application URL: {job.ApplyUrl}");
        builder.AppendLine($"Required skills: {string.Join(", ", job.RequiredSkills)}");
        builder.AppendLine($"Preferred skills: {string.Join(", ", job.PreferredSkills)}");
        builder.AppendLine();
        builder.AppendLine("JOB DESCRIPTION:");
        builder.AppendLine(job.Description);

        return builder.ToString();
    }
}
