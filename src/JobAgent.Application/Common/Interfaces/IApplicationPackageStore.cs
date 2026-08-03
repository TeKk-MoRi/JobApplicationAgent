namespace JobAgent.Application.Common.Interfaces;

public interface IApplicationPackageStore
{
    Task<ApplicationPackageDescriptor?> GetAsync(
        Guid jobId,
        CancellationToken cancellationToken);
}
