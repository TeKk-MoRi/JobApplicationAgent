using System.Text.Json;
using JobAgent.Application.Common.Interfaces;
using JobAgent.Domain.Candidates;
using JobAgent.Infrastructure.Configuration;
using JobAgent.Infrastructure.Serialization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace JobAgent.Infrastructure.Candidates;

public sealed class JsonCandidateProfileProvider(
    IOptions<DataFilesOptions> options,
    IHostEnvironment hostEnvironment)
    : ICandidateProfileProvider
{
    private CandidateProfile? _cachedProfile;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<CandidateProfile> GetAsync(CancellationToken cancellationToken)
    {
        if (_cachedProfile is not null)
            return _cachedProfile;

        await _gate.WaitAsync(cancellationToken);

        try
        {
            if (_cachedProfile is not null)
                return _cachedProfile;

            var path = ResolvePath(options.Value.CandidateProfilePath);
            await using var stream = File.OpenRead(path);

            _cachedProfile = await JsonSerializer.DeserializeAsync<CandidateProfile>(
                stream,
                JsonDefaults.Options,
                cancellationToken)
                ?? throw new InvalidOperationException(
                    $"Candidate profile '{path}' is empty or invalid.");

            return _cachedProfile;
        }
        finally
        {
            _gate.Release();
        }
    }

    private string ResolvePath(string configuredPath) =>
        Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(hostEnvironment.ContentRootPath, configuredPath);
}
