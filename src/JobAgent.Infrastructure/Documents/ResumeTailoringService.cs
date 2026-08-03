using System.Text.RegularExpressions;
using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;

namespace JobAgent.Infrastructure.Documents;

internal sealed class ResumeTailoringService
{
    public TailoredResumeModel Build(
        JobOpportunity job,
        CandidateProfile profile)
    {
        var relevantSkills = BuildRelevantSkillSet(job, profile);
        var skillGroups = profile.ResumeSkillGroups
            .Select(group => new ResumeSkillGroup
            {
                Name = group.Name,
                Skills = group.Skills
                    .OrderByDescending(skill => relevantSkills.Contains(skill))
                    .ThenBy(skill => skill)
                    .ToList()
            })
            .ToArray();

        var topSkills = profile.Skills
            .Where(skill =>
                relevantSkills.Contains(skill.Name) &&
                skill.Category != ExperienceCategory.Planned)
            .OrderBy(skill => skill.Category)
            .Select(skill => skill.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(6)
            .ToArray();

        var summary = BuildSummary(profile, job, topSkills);
        var projects = SelectProjects(profile.Projects, relevantSkills, job.Description);
        var contact = profile.Contact;
        var contactLine = string.Join(
            " | ",
            new[]
            {
                contact.Email,
                contact.LinkedIn,
                contact.GitHub,
                contact.Location,
                contact.RelocationStatement
            }.Where(value => !string.IsNullOrWhiteSpace(value)));

        return new TailoredResumeModel(
            profile.Name,
            profile.ProfessionalTitle,
            contactLine,
            summary,
            skillGroups,
            profile.Experience,
            projects,
            profile.Education);
    }

    private static HashSet<string> BuildRelevantSkillSet(
        JobOpportunity job,
        CandidateProfile profile)
    {
        var relevant = new HashSet<string>(
            job.MatchScore?.MatchedSkills ?? [],
            StringComparer.OrdinalIgnoreCase);

        foreach (var skill in profile.Skills)
        {
            var terms = new[] { skill.Name }.Concat(skill.Aliases);
            if (terms.Any(term => ContainsTerm(job.Description, term)))
                relevant.Add(skill.Name);
        }

        return relevant;
    }

    private static string BuildSummary(
        CandidateProfile profile,
        JobOpportunity job,
        IReadOnlyCollection<string> topSkills)
    {
        var skillText = topSkills.Count > 0
            ? string.Join(", ", topSkills)
            : ".NET backend development, distributed systems, and software architecture";

        var domainText = job.DomainTags.Count > 0
            ? string.Join(", ", job.DomainTags.Take(3))
            : "logistics, financial, CRM, and e-commerce";

        return $"Senior .NET Developer with {profile.YearsOfExperience}+ years of experience " +
               $"delivering scalable backend systems across {domainText} platforms. " +
               $"Strong background in {skillText}, production API development, performance " +
               "optimization, and ownership of business-critical services. Led architecture and " +
               "backend delivery for high-volume systems supporting 200K+ daily orders while " +
               "mentoring engineers and translating complex business requirements into reliable " +
               "technical solutions.";
    }

    private static IReadOnlyCollection<ResumeProject> SelectProjects(
        IReadOnlyCollection<ResumeProject> projects,
        IReadOnlySet<string> relevantSkills,
        string description)
    {
        var selected = projects
            .Where(project =>
                project.Type.Contains("Independent", StringComparison.OrdinalIgnoreCase) ||
                project.Skills.Any(skill => relevantSkills.Contains(skill)))
            .OrderByDescending(project =>
                project.Skills.Count(skill => relevantSkills.Contains(skill)))
            .ThenBy(project => project.Type.Contains("Learning", StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToList();

        var mentionsCloud = Regex.IsMatch(
            description,
            @"\b(azure|cloud|terraform|service bus|managed identity|key vault)\b",
            RegexOptions.IgnoreCase);

        if (mentionsCloud)
        {
            var azureProject = projects.FirstOrDefault(project =>
                project.Name.Contains("Azure", StringComparison.OrdinalIgnoreCase));

            if (azureProject is not null && !selected.Contains(azureProject))
            {
                if (selected.Count == 2)
                    selected.RemoveAt(selected.Count - 1);

                selected.Add(azureProject);
            }
        }

        return selected;
    }

    private static bool ContainsTerm(string text, string term)
    {
        if (string.IsNullOrWhiteSpace(term))
            return false;

        return Regex.IsMatch(
            text,
            $@"(?<![a-z0-9]){Regex.Escape(term)}(?![a-z0-9])",
            RegexOptions.IgnoreCase);
    }
}
