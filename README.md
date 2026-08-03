# Job Application Agent — Backend MVP

A `.NET 10` backend that finds and evaluates migration-focused jobs, analyzes pasted job descriptions, and creates a complete application package for manual submission.

The solution reuses the useful conventions from the E-Commerce project:

- Domain / Application / Infrastructure / API boundaries
- MediatR commands and queries
- FluentValidation pipeline behavior
- `Result<T>` and `ProblemDetails`
- vertical use-case folders
- xUnit and FluentAssertions tests

It intentionally remains one deployable backend. Microservices, YARP, RabbitMQ, Keycloak, and a database would add cost without helping the immediate goal.

## Current MVP capabilities

- Target roles:
  - Senior .NET Developer
  - Senior Backend Developer
  - Lead .NET Developer
  - Technical Lead
  - Backend Software Engineer
- Target countries:
  - Netherlands
  - Norway
  - Finland
  - Germany
  - Canada
  - United Kingdom
- Search window selectable between the past 24 hours and past 7 days.
- Public Arbeitnow job source for Europe and the UK.
- Manual analysis for a job copied from any international website.
- No Iran-focused job boards.
- Remote-only roles rejected because the goal is relocation.
- Explicit no-sponsorship/work-authorization restrictions rejected.
- Missing sponsorship information kept as `NeedsReview`.
- Sponsorship classified as `Confirmed`, `Likely`, `Unknown`, or `NotAvailable` with visible evidence.
- Job fit scored deterministically from technical match, sponsorship, seniority, domain, country, language, and compensation.
- Complete application package generated locally:
  - ATS-friendly tailored résumé (`.docx`)
  - tailored résumé (`.pdf`)
  - cover letter (`.pdf`)
  - application-question answers (`.txt`)
  - job analysis (`.json`)
  - one downloadable ZIP
- Original application URL retained.
- No application form is ever submitted.

## Why there is no database yet

This is a local, single-user MVP. Jobs and application statuses are persisted to:

```text
src/JobAgent.Api/Data/runtime/jobs.json
```

Generated packages are stored under:

```text
src/JobAgent.Api/Data/runtime/packages/
```

The repository writes through a temporary file and serializes access. This is sufficient for one local API process. Add PostgreSQL only when the application becomes multi-user, cloud-hosted, runs several workers concurrently, or needs large-scale reporting/history.

## Run

```bash
dotnet restore JobAgent.slnx
dotnet build JobAgent.slnx
dotnet test JobAgent.slnx
dotnet run --project src/JobAgent.Api
```

Open Swagger at the HTTPS URL printed by ASP.NET Core, normally:

```text
https://localhost:7290/swagger
```

## Fastest workflow for an application

Use:

```http
POST /api/v1/jobs/analyze-and-package
```

Paste the complete job description and basic company metadata. The endpoint analyzes the role and immediately generates the application package when the job is not rejected.

Then open the returned `downloadUrl`, for example:

```text
/api/v1/jobs/{jobId}/package/download
```

A ready request is included in:

```text
src/JobAgent.Api/JobAgent.Api.http
```

## Other API endpoints

```text
POST /api/v1/jobs/search
POST /api/v1/jobs/analyze
POST /api/v1/jobs/import
GET  /api/v1/jobs
GET  /api/v1/jobs/{id}
POST /api/v1/jobs/{id}/package
GET  /api/v1/jobs/{id}/package/download
POST /api/v1/jobs/{id}/application-prompt
POST /api/v1/jobs/{id}/mark-applied
POST /api/v1/jobs/{id}/skip
```

## Sponsorship logic

Hard-negative language such as “no sponsorship,” “must already have the right to work,” or “citizens only” produces `NotAvailable` and rejects the job.

Without hard-negative language, signals contribute to likelihood:

- explicit relocation or immigration support
- company size
- international company/multi-country presence
- English-speaking role in continental Europe
- international engineering team
- senior technical role

An inferred `Likely` result always requires manual verification. Company size and an English description are signals, not proof.

## Résumé safety

The master candidate profile is:

```text
src/JobAgent.Api/Data/candidate-profile.json
```

Professional, project, learning, and planned skills are separated. Azure, Terraform, and Angular are not promoted to professional experience.

The generated résumé keeps this fixed reading order:

1. Name
2. Professional Title
3. Contact Information
4. Professional Summary
5. Skills
6. Professional Experience
7. Projects
8. Education

The DOCX generator uses ordinary paragraphs and real Word bullet numbering. It does not use text boxes, floating shapes, or layout tables.

## Angular

The backend is ready for an Angular client. CORS is enabled for `http://localhost:4200` and `https://localhost:4200`.

See:

```text
docs/ANGULAR_API.md
```

The Angular application is intentionally not included so it can be built as a learning project against a stable API.
