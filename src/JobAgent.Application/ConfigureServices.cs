using System.Reflection;
using FluentValidation;
using JobAgent.Application.Common.Behaviours;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Application.Jobs.Analysis;
using JobAgent.Application.Jobs.Common;
using JobAgent.Domain.Jobs.Services;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace JobAgent.Application;

public static class ConfigureServices
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(
                Assembly.GetExecutingAssembly());
            configuration.AddBehavior(
                typeof(IPipelineBehavior<,>),
                typeof(ValidationBehaviour<,>));
        });

        services.AddSingleton<IJobDescriptionAnalyzer, RuleBasedJobDescriptionAnalyzer>();
        services.AddSingleton<SponsorshipAssessmentService>();
        services.AddSingleton<JobEligibilityPolicy>();
        services.AddSingleton<JobMatchScoreCalculator>();
        services.AddSingleton<JobEvaluationService>();

        return services;
    }
}
