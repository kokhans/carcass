<p align="center">
  <img src="icon.svg" alt="Carcass logo" width="160" height="160">
</p>

# Carcass

Carcass is a modular infrastructure framework for modern .NET applications. It provides reusable building blocks for domain modeling, event sourcing, persistence, HTTP APIs, multitenancy, observability, logging, metadata, and real-time messaging.

Carcass targets .NET 11 and uses native .NET dependency injection, `System.Text.Json`, ASP.NET Core minimal APIs, Entity Framework Core, and MongoDB without adding a runtime framework or hidden dispatch layer.

## Design Rules

- **Building blocks only:** Packages solve one concern and compose through standard .NET hosting and dependency injection.
- **No platform layer:** There is no module kernel, plugin loader, mediator, BDD runner, projection daemon, or stream identifier engine.
- **Explicit behavior:** Handlers, transactions, event serialization, tenant resolution, and projection loops remain application code.
- **Provider neutrality:** `Carcass.Data.Core` owns contracts; Entity Framework Core and MongoDB providers own storage details.
- **Dependency discipline:** Core packages have no third-party runtime dependencies; provider packages keep SDK dependencies local.
- **Final API surface:** Public members have XML documentation, duplicate extension methods are removed, and architecture guard tests enforce boundaries.

## Packages

| Package                            | Purpose                                                                                                                                                       |
| ---------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Carcass.Core`                     | Accessors, `Result<T>`, `DomainException`, serialization, helpers, extensions, notifications, and service locator fallback                                    |
| `Carcass.Http`                     | ASP.NET Core pipeline, correlation, security headers, validation helper, ProblemDetails, Result mapping, identity, CORS, rate limiting, health, and telemetry |
| `Carcass.Logging`                  | Logger adapters, structured redaction, and safe trace, correlation, tenant, and user scopes                                                                   |
| `Carcass.Metadata`                 | Validated in-memory metadata, tenant isolation, and ad-hoc metadata accessors                                                                                 |
| `Carcass.Multitenancy.Core`        | Tenant model, ambient accessor, scopes, stores, resolution contracts, and tenant options                                                                      |
| `Carcass.Multitenancy.AspNetCore`  | HTTP resolution strategies, middleware, request feature, and HTTP extensions                                                                                  |
| `Carcass.OpenApi`                  | Native OpenAPI 3.2 documents, XML documentation, schema conventions, transformers, failure responses, and UI index                                            |
| `Carcass.SignalR`                  | Typed hubs, publishers, envelopes, tenant targeting, connection tracking, validation, outbox dispatch, and metrics                                            |
| `Carcass.Data.Core`                | Optional DDD primitives, sessions, tenant data options, audit, event sourcing, snapshots, outbox, inbox, specifications, health checks, and telemetry         |
| `Carcass.Data.EntityFrameworkCore` | EF Core provider for tenant isolation, audit, soft delete, sessions, event sourcing, snapshots, checkpoints, outbox, inbox, indexes, and health checks        |
| `Carcass.Data.MongoDb`             | MongoDB provider for tenancy, audit, soft delete, sessions, event sourcing, snapshots, checkpoints, outbox, inbox, indexes, and health checks                 |

Detailed package documentation is in `docs/projects/`.

## Quick Start

```bash
dotnet add package Carcass.Core
dotnet add package Carcass.Http
dotnet add package Carcass.Logging
dotnet add package Carcass.OpenApi
dotnet add package Carcass.Data.Core
dotnet add package Carcass.Data.EntityFrameworkCore
```

```csharp
using System.Text.Json;
using Carcass.Core.Abstracts;
using Carcass.Core.Json.Providers;
using Carcass.Http.Validation;
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Snapshotting;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddCarcassLoggerAdapterFactory();
builder.Services.AddCarcassHttp();
builder.Services.AddCarcassOpenApi(options =>
{
    options.Title = "Orders API";
    options.Version = "1.0";
});
builder.Services.AddSingleton<ISerializationProvider>(_ =>
    new SystemTextJsonProvider(new JsonSerializerOptions())
);
builder.Services.AddCarcassEventSourcingDomainEvents();
builder.Services.AddCarcassEventSourcingOptions(new EventSourcingOptions
{
    SnapshotPolicy = SnapshotPolicy.Every(50)
});
builder.Services.AddCarcassEventSourcedAggregateRepository();
// Register the application DbContext, provider, handlers, and validation rules.

WebApplication app = builder.Build();
app.UseCarcassHttp();
app.MapCarcassHealthChecks();
app.UseCarcassOpenApi();
app.UseCarcassOpenApiUi();
app.Run();
```

## Documentation

Start with [docs/README.md](docs/README.md).

- [Getting Started](docs/getting-started.md)
- [Architecture](docs/architecture.md)
- [Packages and Dependency Injection](docs/packages.md)
- [Package Selection](docs/guides/package-selection.md)
- [Domain-Driven Design](docs/guides/domain-driven-design.md)
- [Behavior-Driven Development](docs/guides/bdd.md)
- [CQRS and Explicit Handlers](docs/guides/cqrs.md)
- [Event Sourcing](docs/guides/event-sourcing.md)
- [Sessions, Transactions, Outbox, and Inbox](docs/guides/sessions-outbox-inbox.md)
- [Data Providers](docs/guides/data-providers.md)
- [Multitenancy](docs/guides/multitenancy.md)
- [HTTP API Contracts](docs/guides/http-api-contracts.md)
- [OpenAPI](docs/guides/openapi.md)
- [SignalR](docs/guides/signalr.md)
- [Logging](docs/guides/logging.md)
- [Metadata](docs/guides/metadata.md)
- [Observability](docs/guides/observability.md)
- [Testing](docs/guides/testing.md)
- [AOT and Trimming](docs/guides/aot-trimming.md)
- [Performance](docs/guides/performance.md)
- [Security](docs/guides/security.md)
- [No-Framework Boundaries](docs/guides/no-framework-boundaries.md)
- [Result Usage](docs/guides/result-usage.md)
- [Project Documents](docs/projects/)
- [Releasing](docs/releasing.md)

## Samples

- `samples/Carcass.Sample.Orders`: runnable ASP.NET Core minimal API sample with SQLite, DDD primitives, event sourcing, explicit handlers, validation, and transactional outbox.
- `samples/Carcass.AotSmoke`: Native AOT and trimming smoke sample for event registration, source-generated serialization, dependency injection, and minimal API endpoints.

```bash
dotnet run --project samples/Carcass.Sample.Orders --urls http://127.0.0.1:5080
dotnet test tests/Carcass.Sample.Orders.UnitTests/Carcass.Sample.Orders.UnitTests.csproj
```

## Benchmarking

The dependency-free benchmark console covers extension hot paths, event serialization and replay, snapshots, upcasting, concurrency conflicts, outbox batches, inbox handling, session transactions, and startup registration.

```bash
dotnet run --project benchmarks/Carcass.Benchmarks -c Release
```

Recorded results and the ten percent regression rule are in [docs/guides/performance.md](docs/guides/performance.md).

## Repository Verification

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet format style Carcass.slnx --verify-no-changes --no-restore
dotnet build Carcass.slnx -c Release --no-restore
dotnet test Carcass.slnx -c Release --no-build
```

## Repository Layout

| Path          | Contents                                                        |
| ------------- | --------------------------------------------------------------- |
| `src/`        | Package source and sibling package READMEs                      |
| `tests/`      | Unit, integration, guard, and sample tests                      |
| `samples/`    | Orders sample and AOT smoke sample                              |
| `benchmarks/` | Dependency-free benchmark console                               |
| `docs/`       | Guides, project documents, architecture, and reference material |
| `scripts/`    | Packaging and environment scripts                               |

## Contributing and Security

- Contribution guidelines: [CONTRIBUTING.md](CONTRIBUTING.md)
- Security policy: [SECURITY.md](SECURITY.md)
- License: [LICENSE](LICENSE)
- Changelog: [CHANGELOG.md](CHANGELOG.md)
- Open work: [TODO.md](TODO.md)

## License

MIT License. See [LICENSE](LICENSE).
