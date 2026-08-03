namespace JobAgent.Infrastructure.Configuration;

public sealed class DataFilesOptions
{
    public const string SectionName = "DataFiles";

    public string CandidateProfilePath { get; init; } =
        "Data/candidate-profile.json";

    public string SampleJobsPath { get; init; } =
        "Data/sample-jobs.json";

    public string JobsStorePath { get; init; } =
        "Data/runtime/jobs.json";

    public string PackagesRootPath { get; init; } =
        "Data/runtime/packages";
}
