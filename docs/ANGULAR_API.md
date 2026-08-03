# Angular Integration Contract

The backend workflow is complete enough to build the Angular client independently.

## Suggested routes

```text
/search
/jobs
/jobs/:id
/jobs/:id/application-package
/profile
/settings/sources
```

## API calls

```text
POST /api/v1/jobs/search
POST /api/v1/jobs/analyze
POST /api/v1/jobs/analyze-and-package
POST /api/v1/jobs/import
GET  /api/v1/jobs
GET  /api/v1/jobs/{id}
POST /api/v1/jobs/{id}/package
GET  /api/v1/jobs/{id}/package/download
POST /api/v1/jobs/{id}/application-prompt
POST /api/v1/jobs/{id}/mark-applied
POST /api/v1/jobs/{id}/skip
```

## UI rules

- Display every score component, not only the total.
- Display sponsorship status, confidence, evidence, and signals.
- Distinguish `Eligible`, `NeedsReview`, and `Rejected`.
- Provide a package download button after generation.
- The Apply button only opens `applyUrl` in a new browser tab.
- Never implement automatic form submission.
- Require the user to review generated documents before marking an application as submitted.

The API allows CORS from Angular development servers at `http://localhost:4200` and `https://localhost:4200`.
