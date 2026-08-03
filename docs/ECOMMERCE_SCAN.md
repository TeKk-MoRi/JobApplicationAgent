# E-Commerce Solution Scan and Reuse Decisions

## What was inspected

The uploaded solution contains 149 C# source files and approximately 6,224 lines of C# across:

- `ECommerce.BuildingBlocks`
- YARP Gateway
- Catalog API/Application/Domain/Infrastructure/Contracts
- IdentityAccess API/Application/Domain/Infrastructure/Contracts
- Domain, application, API, and infrastructure test projects
- local packaged BuildingBlocks NuGet versions
- Git history through the current `master` commit

The codebase currently uses .NET 10, MediatR, FluentValidation, EF Core, PostgreSQL, Keycloak, YARP, xUnit, FluentAssertions, Moq, and Testcontainers.

## Patterns reused

### 1. Layer direction

The starter preserves the useful dependency direction:

```text
API -> Application -> Domain
API -> Infrastructure -> Application/Domain
Tests -> project under test
```

### 2. Vertical use cases

The Catalog service organizes commands and queries under feature/use-case folders. The agent follows this approach for:

- SearchJobs
- ImportJob
- GetJobs
- GetJobById
- GenerateApplicationPrompt

### 3. Result model

The e-commerce `Error`, `ErrorType`, `Result`, and `Result<T>` approach is retained and cleaned up. API controllers map failed results to RFC-style `ProblemDetails`.

### 4. MediatR and validation

The application project registers handlers and a FluentValidation pipeline behavior. Unlike the source solution, this starter also includes a global validation exception handler so invalid requests do not accidentally become HTTP 500 responses.

### 5. DI registration extensions

Each project owns a clear registration method:

- `AddApplicationServices()`
- `AddInfrastructureServices()`

### 6. Test style

The starter follows the existing xUnit + FluentAssertions style and separates domain and application tests.

## Patterns deliberately not reused yet

### Separate BuildingBlocks NuGet package

The e-commerce system has multiple independent services, so a packaged technical building block can be useful. The agent currently has one backend. Creating and versioning another local NuGet package would add friction without a real boundary.

The Result types therefore live in Application. They can be extracted later if another deployable service genuinely needs them.

### Microservices and Gateway

The job agent does not initially need multiple APIs or YARP. Search, ranking, candidate data, and package preparation belong in one product boundary for now.

### Keycloak and permission checks

Version one is a single-user local application. Authentication can wait until the agent is deployed or used by multiple users.

### EF Core and PostgreSQL

The domain model and workflow will change while the product is learned. An in-memory repository gives a complete working vertical slice without premature migrations. EF Core is the next persistence step once the model is accepted.

### Domain events

The e-commerce Catalog aggregate raises domain events and dispatches them from an EF interceptor. No current agent workflow requires eventual side effects. Domain events will be useful later for events such as `JobShortlisted` or `ApplicationPackageGenerated`, especially if document generation moves to a worker.

### RabbitMQ/MassTransit

No asynchronous distributed boundary exists yet. A background queue is justified later when searches and PDF generation become long-running.

### Contracts project

The e-commerce services need inter-service contracts. The agent has no inter-service communication yet. HTTP request contracts remain inside the API.

## Source-code observations worth improving in future e-commerce work

These observations were not copied into the starter:

- There are two Catalog validation behavior files/names, which creates duplication.
- `Entity.cs` has a namespace/file organization inconsistency around `Catalog.Domain.Common.Events`.
- JWT configuration sets an audience but currently disables `ValidateAudience`; the planned separate API audiences should correct this.
- Some application queries depend directly on EF Core `DbSet`/`IQueryable`, coupling Application to EF. The agent starter uses repository ports instead.
- Domain exceptions are converted to Result values in individual handlers; a consistent domain-error strategy would reduce repetition.
- Validation exceptions need centralized API handling.
- Gateway route versions are inconsistent between external and internal Catalog/Identity routes and should remain deliberate.

## Result

The new starter should feel familiar to work on after the e-commerce project, without turning a single-user learning product into a premature distributed system.
