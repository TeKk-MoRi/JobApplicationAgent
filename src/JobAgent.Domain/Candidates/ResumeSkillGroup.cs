namespace JobAgent.Domain.Candidates;

public sealed class ResumeSkillGroup
{
    public string Name { get; init; } = string.Empty;
    public List<string> Skills { get; init; } = [];
}
