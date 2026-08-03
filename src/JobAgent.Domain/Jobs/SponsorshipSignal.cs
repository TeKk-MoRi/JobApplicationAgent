namespace JobAgent.Domain.Jobs;

public sealed record SponsorshipSignal(
    string Code,
    string Description,
    int Score,
    SponsorshipSignalType Type,
    string Evidence);
