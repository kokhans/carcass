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

