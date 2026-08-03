namespace JobAgent.Domain.Candidates;

public sealed class ResumeProject
{
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string StartDate { get; init; } = string.Empty;
    public string EndDate { get; init; } = string.Empty;
    public string? Url { get; init; }
    public string Description { get; init; } = string.Empty;
    public List<string> Skills { get; init; } = [];
    public List<string> Bullets { get; init; } = [];
}
