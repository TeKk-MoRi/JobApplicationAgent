namespace JobAgent.Domain.Jobs;

public sealed record JobMatchScore(
    decimal Total,
    decimal Technical,
    decimal Sponsorship,
    decimal Seniority,
    decimal Domain,
    decimal Country,
    decimal Language,
    decimal Compensation,
    MatchClassification Classification,
    IReadOnlyCollection<string> MatchedSkills,
    IReadOnlyCollection<string> MissingRequiredSkills);
