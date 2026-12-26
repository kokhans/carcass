# Package Dependency Map and Block Selection

Carcass packages are modular and reference only the building blocks they need. Consumers reference only the packages required for the application shape. Provider packages never depend on each other.

## Package Dependency Direction

| Package                            | Carcass dependencies                                             | External dependencies                                                                                                                                                      | Selection guidance                                                                                                                                                              |
| ---------------------------------- | ---------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Carcass.Core`                     | None                                                             | `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Options.ConfigurationExtensions`                                                                         | Required by every Carcass application. Provides accessors, `Result<T>`, serialization, helpers, extensions, and locator support.                                                |
| `Carcass.Logging`                  | `Carcass.Core`                                                   | None                                                                                                                                                                       | Add for logger adapters, redaction, and safe scope enrichment.                                                                                                                  |
| `Carcass.Metadata`                 | `Carcass.Core`                                                   | None                                                                                                                                                                       | Add for tenant-aware metadata and ad-hoc metadata accessors.                                                                                                                    |
| `Carcass.Multitenancy.Core`        | `Carcass.Core`                                                   | None                                                                                                                                                                       | Add for framework-agnostic tenants, ambient tenant scopes, stores, and options.                                                                                                 |
| `Carcass.Multitenancy.AspNetCore`  | `Carcass.Multitenancy.Core`                                      | ASP.NET Core framework                                                                                                                                                     | Add when tenants resolve from HTTP headers, claims, routes, or host values.                                                                                                     |
| `Carcass.Http`                     | `Carcass.Core`, `Carcass.Logging`                                | ASP.NET Core framework, `IdentityModel`                                                                                                                                    | Add for the HTTP pipeline, ProblemDetails, validation helpers, correlation, identity accessors, CORS, telemetry, and health endpoints.                                          |
| `Carcass.OpenApi`                  | `Carcass.Core`                                                   | ASP.NET Core framework, `Microsoft.AspNetCore.OpenApi`                                                                                                                     | Add for OpenAPI 3.2 documents, schema conventions, transformers, failure response schemas, and the document index UI.                                                           |
| `Carcass.Data.Core`                | `Carcass.Core`                                                   | `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Diagnostics.HealthChecks.Abstractions`                                                                   | Add for provider-neutral session, event sourcing, snapshot, outbox, inbox, health check, and telemetry contracts.                                                               |
| `Carcass.Data.EntityFrameworkCore` | `Carcass.Core`, `Carcass.Data.Core`                              | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Relational`, `Microsoft.EntityFrameworkCore.Tools`, `Microsoft.Extensions.Options.ConfigurationExtensions` | Choose for relational persistence with EF Core. Owns EF Core support models, transactions, event and outbox stores, snapshots, checkpoints, inbox, and storage health checks.   |
| `Carcass.Data.MongoDb`             | `Carcass.Data.Core`                                              | `MongoDB.Driver`, `Microsoft.Extensions.Options.ConfigurationExtensions`                                                                                                   | Choose for MongoDB persistence. Owns MongoDB sessions, transactions, event and outbox stores, snapshots, checkpoints, inbox, index creation helpers, and storage health checks. |
| `Carcass.SignalR`                  | `Carcass.Core`, `Carcass.Data.Core`, `Carcass.Multitenancy.Core` | ASP.NET Core framework                                                                                                                                                     | Add for typed hubs, envelopes, tenant targeting, outbox dispatch, and metrics.                                                                                                  |

## Provider Isolation

- `Carcass.Data.EntityFrameworkCore` and `Carcass.Data.MongoDb` do not reference each other.
- `Carcass.Core` has no Carcass project references, no ASP.NET Core framework reference, and no provider dependency.
- `Carcass.Http`, `Carcass.Logging`, and `Carcass.Metadata` do not reference data providers.
- `IdentityModel` remains an HTTP package dependency. EF Core packages remain EF Core provider dependencies. `MongoDB.Driver` remains a MongoDB provider dependency. `Microsoft.AspNetCore.OpenApi` remains an OpenAPI package dependency.

## Application Shapes

| Application shape                                 | Required packages                                 | Optional packages                                                             |
| ------------------------------------------------- | ------------------------------------------------- | ----------------------------------------------------------------------------- |
| Minimal API with validation and problem responses | `Carcass.Http`                                    | `Carcass.Logging`, `Carcass.OpenApi`                                          |
| HTTP API with tenant resolution                   | `Carcass.Http`, `Carcass.Multitenancy.AspNetCore` | `Carcass.Metadata`, `Carcass.OpenApi`                                         |
| Event-sourced application on EF Core              | `Carcass.Data.EntityFrameworkCore`                | `Carcass.Http`, `Carcass.OpenApi`, `Carcass.Multitenancy.AspNetCore`          |
| Event-sourced application on MongoDB              | `Carcass.Data.MongoDb`                            | `Carcass.Http`, `Carcass.OpenApi`, `Carcass.Multitenancy.AspNetCore`          |
| In-process tests with provider-neutral handlers   | `Carcass.Data.Core`                               | `Carcass.Http` for endpoint tests                                             |
| Real-time notifications                           | `Carcass.SignalR`                                 | `Carcass.Http`, `Carcass.Data.EntityFrameworkCore`, or `Carcass.Data.MongoDb` |
| Metadata-only service                             | `Carcass.Metadata`                                | `Carcass.Http`, `Carcass.Multitenancy.AspNetCore`                             |

## Guard Tests

`tests/Carcass.Core.UnitTests/DependencyGuardTests.cs` enforces the boundaries.

- Source project package references must match the approved prefixes: `Microsoft.AspNetCore.`, `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.`, `MongoDB.Driver`, or `IdentityModel`.
- `Carcass.Core` cannot reference another Carcass project.
- EF Core and MongoDB providers cannot reference each other.
- HTTP, logging, and metadata packages cannot reference `Carcass.Data.Core`.
- Every source project has a sibling `README.md`.
- Event sourcing source files cannot contain `Type.GetType` or `AssemblyQualifiedName`.
- `Directory.Packages.props` cannot contain MediatR, Autofac, Newtonsoft.Json, Dapper, or Serilog.

Adding a forbidden package or project reference fails the guard test with the offending project or package name.

## Selection Process

1. Start with `Carcass.Core` only when the application needs accessors, `Result<T>`, serialization, or shared helpers.
2. Add `Carcass.Http` for ASP.NET Core APIs that need validation, ProblemDetails, correlation, identity helpers, or the HTTP pipeline.
3. Add `Carcass.OpenApi` only when the API needs generated documentation.
4. Add `Carcass.Logging` when structured redaction and safe scope enrichment are required.
5. Add `Carcass.Multitenancy.Core` for tenant modeling and scopes, then add `Carcass.Multitenancy.AspNetCore` only for HTTP tenant resolution.
6. Add `Carcass.Data.Core` for provider-neutral data contracts, domain primitives, event sourcing, outbox, or inbox.
7. Choose exactly one provider package: `Carcass.Data.EntityFrameworkCore` or `Carcass.Data.MongoDb`.
8. Add `Carcass.SignalR` only when the application exposes typed real-time hubs.
9. Add `Carcass.Metadata` only when the application needs validated metadata storage or ad-hoc metadata.
10. Verify the dependency graph with `DependencyGuardTests` after adding a package reference.

## Dependency Flow

```mermaid
flowchart LR
    Consumer[Application] --> Core[Carcass.Core]
    Consumer --> Http[Carcass.Http]
    Consumer --> OpenApi[Carcass.OpenApi]
    Consumer --> Data[Data.Core]
    Consumer --> EF[Data.EntityFrameworkCore]
    Consumer --> Mongo[Data.MongoDb]
    Consumer --> MT[Multitenancy.Core]
    Consumer --> MTA[Multitenancy.AspNetCore]
    Consumer --> SignalR[Carcass.SignalR]
    Consumer --> Logging[Carcass.Logging]
    Consumer --> Metadata[Carcass.Metadata]
```

Never add both provider packages to the same application unless the application explicitly supports two persistence backends. Keep provider selection in the composition root.

## Versioning and Package Identity

All packages in the repository share the same version and release process. A change to a shared dependency is evaluated across the full solution. Package lock files are committed and CI restores with `--locked-mode`.

When adding a dependency:

1. Add the central `PackageVersion` to `Directory.Packages.props`.
2. Add the package reference without a version to the owning project only.
3. Run a normal `dotnet restore Carcass.slnx` to regenerate lock files.
4. Run the full verification command.
5. Update the relevant project document and package README.

## Block Boundaries

- Provider packages own their database SDK and schema support.
- `Carcass.Http` owns ASP.NET Core pipeline and ProblemDetails behavior; it does not own OpenAPI documents.
- `Carcass.OpenApi` owns OpenAPI document generation and transformers; it does not own HTTP validation.
- `Carcass.Logging` owns adapters, redaction, and scopes; it does not own logging sinks.
- `Carcass.Metadata` owns metadata contracts and in-memory storage; it does not own durable storage.
- `Carcass.Multitenancy.Core` owns tenant state and resolution contracts; `Carcass.Multitenancy.AspNetCore` owns HTTP adapters.
- `Carcass.SignalR` owns SignalR message envelopes and tenant targeting; it does not own a backplane.
- `Carcass.Data.Core` owns provider-neutral persistence contracts; provider packages own storage details.

