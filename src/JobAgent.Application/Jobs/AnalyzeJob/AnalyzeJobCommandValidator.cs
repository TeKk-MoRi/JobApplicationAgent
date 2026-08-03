using FluentValidation;

namespace JobAgent.Application.Jobs.AnalyzeJob;

public sealed class AnalyzeJobCommandValidator : AbstractValidator<AnalyzeJobCommand>
{
    public AnalyzeJobCommandValidator()
    {
        RuleFor(command => command.Source)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(command => command.Title)
            .NotEmpty()
            .MaximumLength(250);

        RuleFor(command => command.Company)
            .NotEmpty()
            .MaximumLength(250);

        RuleFor(command => command.Country)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(command => command.Description)
            .NotEmpty()
            .MinimumLength(50);

        RuleFor(command => command.ApplyUrl)
            .NotEmpty()
            .Must(value => Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                           (uri.Scheme == Uri.UriSchemeHttp ||
                            uri.Scheme == Uri.UriSchemeHttps))
            .WithMessage("ApplyUrl must be an absolute HTTP or HTTPS URL.");

        RuleFor(command => command.CompanyEmployeeCount)
            .GreaterThan(0)
            .When(command => command.CompanyEmployeeCount.HasValue);

        RuleFor(command => command.CompanyCountryCount)
            .GreaterThan(0)
            .When(command => command.CompanyCountryCount.HasValue);
    }
}
