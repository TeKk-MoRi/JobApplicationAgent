# Adding a Job Source

Every source implements:

```csharp
public interface IJobSource
{
    string Name { get; }

    Task<IReadOnlyCollection<JobOpportunity>> SearchAsync(
        JobSearchCriteria criteria,
        CancellationToken cancellationToken);
}
```

## Rules

1. Use an official API or permitted feed when available.
2. Respect the website's terms, robots rules, authentication, and rate limits.
3. Do not bypass CAPTCHAs or anti-bot protections.
4. Do not submit applications.
5. Keep the original application URL.
6. Return the original description and sponsorship evidence.
7. Treat missing sponsorship evidence as `Unknown`, not `Confirmed`.
8. Do not include Iran-focused sources; this product targets migration roles in the configured countries.

## Adapter steps

1. Create `Infrastructure/JobSources/<SourceName>JobSource.cs`.
2. Map external data into `JobOpportunity.Create(...)`.
3. Register it in `Infrastructure/ConfigureServices.cs`:

```csharp
services.AddHttpClient<ExampleJobSource>();
services.AddTransient<IJobSource>(sp => sp.GetRequiredService<ExampleJobSource>());
```

4. Add fixture-based tests for parsing and mapping.
5. Confirm that a source failure does not stop other sources. The SearchJobs handler already isolates source errors.
6. Deduplication is handled after all sources return.

## Recommended first real sources

Start with company Applicant Tracking System pages or APIs that expose structured jobs, such as Greenhouse or Lever career pages. Add broad search engines only after the adapter and deduplication design is proven.
