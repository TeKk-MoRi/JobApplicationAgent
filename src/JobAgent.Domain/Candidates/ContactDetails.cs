namespace JobAgent.Domain.Candidates;

public sealed class ContactDetails
{
    public string Email { get; init; } = string.Empty;
    public string LinkedIn { get; init; } = string.Empty;
    public string GitHub { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public string RelocationStatement { get; init; } = string.Empty;
}
