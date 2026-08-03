using JobAgent.Application.Common.Interfaces;
using JobAgent.Infrastructure.Candidates;
using JobAgent.Infrastructure.Configuration;
using JobAgent.Infrastructure.Documents;
using JobAgent.Infrastructure.JobSources;
using JobAgent.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobAgent.Infrastructure;

public static class ConfigureServices
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<DataFilesOptions>(
            configuration.GetSection(DataFilesOptions.SectionName));
        services.Configure<JobSourcesOptions>(
            configuration.GetSection(JobSourcesOptions.SectionName));

        services.AddSingleton<IJobOpportunityRepository,
            JsonFileJobOpportunityRepository>();
        services.AddSingleton<ICandidateProfileProvider,
            JsonCandidateProfileProvider>();
        services.AddSingleton<IApplicationPromptBuilder,
            ApplicationPromptBuilder>();

        services.AddSingleton<FileApplicationPackageService>();
        services.AddSingleton<IApplicationPackageGenerator>(provider =>
            provider.GetRequiredService<FileApplicationPackageService>());
        services.AddSingleton<IApplicationPackageStore>(provider =>
            provider.GetRequiredService<FileApplicationPackageService>());

        var sourceOptions = configuration
            .GetSection(JobSourcesOptions.SectionName)
            .Get<JobSourcesOptions>()
            ?? new JobSourcesOptions();

        if (sourceOptions.EnableSampleSource)
            services.AddSingleton<IJobSource, JsonFileJobSource>();

        if (sourceOptions.Arbeitnow.Enabled)
        {
            services.AddHttpClient<ArbeitnowJobSource>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(
                    "JobApplicationAgent/1.0");
            });

            services.AddTransient<IJobSource>(provider =>
                provider.GetRequiredService<ArbeitnowJobSource>());
        }

        return services;
    }
}
