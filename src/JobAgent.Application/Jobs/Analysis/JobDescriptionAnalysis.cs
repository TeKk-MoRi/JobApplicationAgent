using JobAgent.Domain.Jobs;

namespace JobAgent.Application.Common.Interfaces;

public sealed record JobDescriptionAnalysis(
    IReadOnlyCollection<string> RequiredSkills,
    IReadOnlyCollection<string> PreferredSkills,
    IReadOnlyCollection<string> DomainTags,
    LanguageRequirement LanguageRequirement,
    bool RelocationMentioned);
