# Validation Notes

The backend MVP was statically checked for:

- valid XML in every `.csproj` and `.slnx` file;
- valid JSON in configuration and candidate/job data files;
- existing project-reference paths;
- balanced C# delimiters;
- no duplicate internal source files;
- no `bin`, `obj`, `.git`, `.idea`, runtime package, or secret files;
- no JobVision/Iran-focused source adapter;
- four-state sponsorship classification;
- explicit no-sponsorship/work-authorization rejection;
- unknown sponsorship retained for review;
- remote-role, country, title, and date-window policies;
- JSON persistence and package-directory configuration;
- API routes for search, analysis, one-call package generation, download, and manual status tracking;
- domain and application tests for the core eligibility, sponsorship, scoring, and search workflow.

A real `dotnet restore`, `dotnet build`, and `dotnet test` could not be executed in the artifact environment because the .NET SDK is unavailable there. Run these commands in Rider before merging the replacement into `main`:

```bash
dotnet restore JobAgent.slnx
dotnet build JobAgent.slnx
dotnet test JobAgent.slnx
```
