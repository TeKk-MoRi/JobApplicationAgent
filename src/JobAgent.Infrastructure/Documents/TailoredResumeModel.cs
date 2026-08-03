using JobAgent.Domain.Candidates;

namespace JobAgent.Infrastructure.Documents;

internal sealed record TailoredResumeModel(
    string Name,
    string ProfessionalTitle,
    string ContactLine,
    string Summary,
    IReadOnlyCollection<ResumeSkillGroup> SkillGroups,
    IReadOnlyCollection<ResumeExperience> Experience,
    IReadOnlyCollection<ResumeProject> Projects,
    IReadOnlyCollection<EducationEntry> Education);
