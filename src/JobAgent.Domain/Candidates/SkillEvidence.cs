namespace JobAgent.Domain.Candidates;

public sealed class SkillEvidence
{
    public string Name { get; init; } = string.Empty;

    public ExperienceCategory Category { get; init; }

    public List<string> Aliases { get; init; } = [];

    public string Evidence { get; init; } = string.Empty;

    public bool CanAppearInProfessionalSummary { get; init; }
}
