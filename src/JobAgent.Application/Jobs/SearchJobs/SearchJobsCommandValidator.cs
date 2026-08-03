using FluentValidation;

namespace JobAgent.Application.Jobs.SearchJobs;

public sealed class SearchJobsCommandValidator : AbstractValidator<SearchJobsCommand>
{
    public SearchJobsCommandValidator()
    {
        RuleFor(command => command.FreshnessWindow)
            .IsInEnum();
    }
}
