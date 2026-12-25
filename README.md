<p align="center">
  <img src="icon.svg" alt="Carcass logo" width="160" height="160">
</p>

# Carcass [![GitHub](https://img.shields.io/github/license/kokhans/carcass?style=flat-square)](LICENSE)

Carcass is an open-source, modular infrastructure framework for modern .NET applications on .NET 11. Applications reference only the packages they need, and every package ships native `Microsoft.Extensions.DependencyInjection` registration.

The v3 release is native-only. Carcass does not ship Autofac packages, per-tenant child containers, or container override emulation.

## Features

### Core and Serialization

- `Result<T>`, `ResultExecutor`, accessors, helpers, extensions, and argument verification in `Carcass.Core`.
- `ISerializationProvider` with a System.Text.Json implementation, async stream APIs, real `TryDeserialize` behavior, value-type support, and invariant-culture `DateOnly` and `TimeOnly` converters.

### Multitenancy

- Framework-agnostic tenant model, ambient `AsyncLocal` context, nested scopes, background helpers, tenant stores, and tenant options in `Carcass.Multitenancy.Core`.
- ASP.NET Core header, path, claim, host, and composite resolution strategies, middleware, request feature, and `HttpContext` extensions in `Carcass.Multitenancy.AspNetCore`.
- Strict missing and conflicting tenant handling with validated tenant options.

### Data Access

- Provider-neutral transactional sessions, tenant data options, audit redaction, event sourcing, snapshots, checkpoints, outbox, inbox, and query specifications in `Carcass.Data.Core`.
- Entity Framework Core provider with shared database, database-per-tenant, and schema-per-tenant isolation, global tenant filters, automatic assignment, protected updates, soft delete, audit v2, transactional sessions, event sourcing, snapshots, checkpoints, transactional outbox, and inbox in `Carcass.Data.EntityFrameworkCore`.
- MongoDB provider with database-per-tenant and collection prefix isolation, tenant filters on every operation, soft delete, audit parity, event sourcing, snapshots, checkpoints, outbox, and inbox in `Carcass.Data.MongoDb`.

### HTTP and API Documentation

- HTTP pipeline bootstrap, correlation handling, security headers, ProblemDetails mapping, `Result` HTTP mapping, scoped identity accessors, claim and permission helpers, expanded CORS options, rate limiting, health checks, output cache, response compression, and OpenTelemetry semantic attributes in `Carcass.Http`.
- Native .NET 11 OpenAPI 3.2 document generation, XML documentation, deprecation mapping, security metadata, tenant and correlation headers, schema conventions, multi-document support, transformer hooks, and a lightweight document index UI in `Carcass.OpenApi`.

### Real-Time Communication

- Typed SignalR hubs and publishers, message envelopes, tenant-scoped targeting, connection tracking, validation, safe error mapping, authentication refresh support, outbox dispatch, metrics, and a recording test publisher in `Carcass.SignalR`.

### Metadata and Logging

- Validated, tenant-aware in-memory metadata and conflict-aware ad-hoc metadata accessors in `Carcass.Metadata`.
- Typed and non-generic logger adapters with structured redaction and safe correlation, tenant, and user scope enrichment in `Carcass.Logging`.

## Getting Started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- Visual Studio, JetBrains Rider, or Visual Studio Code

### Installation

```bash
dotnet add package Carcass.Core
```

Install only the modules an application needs:

```bash
dotnet add package Carcass.Http
dotnet add package Carcass.OpenApi
dotnet add package Carcass.Multitenancy.Core
dotnet add package Carcass.Multitenancy.AspNetCore
dotnet add package Carcass.Data.EntityFrameworkCore
```

### Quick Start

```csharp
using Carcass.Core;
using Carcass.Core.Json.Settings;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassNullableUserIdAccessor();
services.AddCarcassNullableCorrelationIdAccessor();
services.AddCarcassNullableTenantIdAccessor();
services.AddCarcassSystemTextJsonProvider(SystemTextJsonSettings.Defaults());

Result<string> result = await ResultExecutor.ExecuteAsync(
    cancellationToken => LoadValueAsync(cancellationToken),
    cancellationToken
);
```

Use the HTTP pipeline and OpenAPI packages together in an ASP.NET Core application:

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttp(configuration);
services.AddCarcassOpenApi(options =>
{
    options.Title = "Orders API";
    options.Version = "v1";
});

WebApplication app = builder.Build();
app.UseCarcassHttp();
app.MapControllers();
app.MapCarcassHealthChecks();
app.UseCarcassOpenApi();
app.UseCarcassOpenApiUi();
```

## Packages

Each package owns full documentation in its project root.

| Package                            | Description                                                                              | Project Documentation                                                |
| ---------------------------------- | ---------------------------------------------------------------------------------------- | -------------------------------------------------------------------- |
| `Carcass.Core`                     | Core abstractions, accessors, results, JSON serialization, helpers, and extensions       | [README](src/Carcass.Core/README.md)                                 |
| `Carcass.Http`                     | HTTP pipeline, identity, claims, CORS, correlation, and ProblemDetails helpers           | [README](src/Carcass.Http/README.md)                                 |
| `Carcass.Logging`                  | Logging adapters with redaction and safe scope enrichment                                | [README](src/Carcass.Logging/README.md)                              |
| `Carcass.Metadata`                 | Validated, tenant-aware metadata and ad-hoc metadata accessors                           | [README](src/Carcass.Metadata/README.md)                             |
| `Carcass.OpenApi`                  | Native .NET 11 OpenAPI 3.2 documents, schemas, transformers, and UI index                | [README](src/Carcass.OpenApi/README.md)                              |
| `Carcass.SignalR`                  | Typed hubs, publishers, envelopes, tenant targeting, outbox dispatch, and metrics        | [README](src/Carcass.SignalR/README.md)                              |
| `Carcass.Multitenancy.Core`        | Tenant model, ambient context, scopes, stores, options, and contracts                    | [README](src/Multitenancy/Carcass.Multitenancy.Core/README.md)       |
| `Carcass.Multitenancy.AspNetCore`  | ASP.NET Core strategies, middleware, request feature, and HTTP extensions                | [README](src/Multitenancy/Carcass.Multitenancy.AspNetCore/README.md) |
| `Carcass.Data.Core`                | Provider-neutral data, audit, event sourcing, outbox, inbox, and specification contracts | [README](src/Data/Carcass.Data.Core/README.md)                       |
| `Carcass.Data.EntityFrameworkCore` | Entity Framework Core provider with tenant isolation, audit, event sourcing, and outbox  | [README](src/Data/Carcass.Data.EntityFrameworkCore/README.md)        |
| `Carcass.Data.MongoDb`             | MongoDB provider with tenant isolation, audit, event sourcing, and outbox                | [README](src/Data/Carcass.Data.MongoDb/README.md)                    |

## Guides

- [Getting Started](docs/getting-started.md)
- [Packages and Dependency Injection](docs/packages.md)
- [Releasing](docs/releasing.md)
- [Security Policy](SECURITY.md)
- [Contributing](CONTRIBUTING.md)

## Removed Packages and Breaking Changes

- `Carcass.Swashbuckle` is replaced by `Carcass.OpenApi`.
- Separate `Carcass.Json.*` and `Carcass.Yaml.*` packages are removed. JSON serialization is included in `Carcass.Core`.
- The v3 packages target `net11.0` and do not provide compatibility with draft v2 APIs.

### MediatR Contracts

`Carcass.Data.Core` references `MediatR.Contracts` `2.0.1` (Apache-2.0) for the `INotification` contract used by `IAuditEntryNotification`. Carcass does not reference the `MediatR` implementation package.

## Local NuGet

The packaging script restores the solution, packs every `src` project, and publishes the resulting packages with `dotnet nuget push`.

```powershell
pwsh ./scripts/NuGetPackAndPublish.ps1 -Version '3.0.0'
```

- The default destination is the local `local-feed` directory.
- Pass `-Source <path-or-url>` to publish elsewhere.
- Pass `-ApiKey <key>` for remote sources that require an API key.
- Pass `-SkipRestore` to reuse an existing restore.
- Every package project owns a sibling `README.md`, and the pack fails when one is missing.

## Repository Development

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet format style Carcass.slnx --verify-no-changes --no-restore
dotnet build Carcass.slnx -c Release --no-restore
dotnet test Carcass.slnx -c Release --no-build
```

CI restores in locked mode, verifies code style, builds with analyzers and warnings treated as errors, runs the test suite with coverage collection, and uploads the coverage report as an artifact.

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for release notes and version history, and [docs/releasing.md](docs/releasing.md) for the release process.

## License

This project is licensed under the [MIT license](LICENSE).
