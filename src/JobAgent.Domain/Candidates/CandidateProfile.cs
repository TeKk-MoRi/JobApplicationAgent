namespace JobAgent.Domain.Candidates;

public sealed class CandidateProfile
{
    public string Name { get; init; } = string.Empty;
    public string ProfessionalTitle { get; init; } = string.Empty;
    public string CurrentCountry { get; init; } = string.Empty;
    public int YearsOfExperience { get; init; }
    public string MasterSummary { get; init; } = string.Empty;
    public ContactDetails Contact { get; init; } = new();
    public List<string> TargetTitles { get; init; } = [];
    public List<string> TargetCountries { get; init; } = [];
    public List<string> Domains { get; init; } = [];
    public List<SkillEvidence> Skills { get; init; } = [];
    public List<ResumeSkillGroup> ResumeSkillGroups { get; init; } = [];
    public List<ResumeExperience> Experience { get; init; } = [];
    public List<ResumeProject> Projects { get; init; } = [];
    public List<EducationEntry> Education { get; init; } = [];
    public ApplicationDefaults ApplicationDefaults { get; init; } = new();
    public List<string> ImmutableResumeSections { get; init; } = [];
    public List<string> ResumeGuardrails { get; init; } = [];
}
