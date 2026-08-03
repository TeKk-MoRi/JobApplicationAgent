namespace JobAgent.Domain.Candidates;

public sealed class ResumeExperience
{
    public string Title { get; init; } = string.Empty;
    public string Company { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;
    public string StartDate { get; init; } = string.Empty;
    public string EndDate { get; init; } = string.Empty;
    public string CompanyDescription { get; init; } = string.Empty;
    public List<string> Bullets { get; init; } = [];
}
