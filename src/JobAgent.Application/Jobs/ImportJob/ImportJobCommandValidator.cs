using FluentValidation;

namespace JobAgent.Application.Jobs.ImportJob;

public sealed class ImportJobCommandValidator : AbstractValidator<ImportJobCommand>
{
    public ImportJobCommandValidator()
    {
        RuleFor(command => command.Source).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Title).NotEmpty().MaximumLength(250);
        RuleFor(command => command.Company).NotEmpty().MaximumLength(250);
        RuleFor(command => command.Country).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Description).NotEmpty();
        RuleFor(command => command.ApplyUrl).NotEmpty();
        RuleFor(command => command.PublishedAtUtc).NotEmpty();
        RuleFor(command => command.WorkplaceType).IsInEnum();
        RuleFor(command => command.SponsorshipStatus).IsInEnum();
        RuleFor(command => command.LanguageRequirement).IsInEnum();
        RuleFor(command => command.FreshnessWindow).IsInEnum();
    }
}
