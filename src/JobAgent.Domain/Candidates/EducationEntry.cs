namespace JobAgent.Domain.Candidates;

public sealed class EducationEntry
{
    public string Degree { get; init; } = string.Empty;
    public string Institution { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public string Graduation { get; init; } = string.Empty;
}
