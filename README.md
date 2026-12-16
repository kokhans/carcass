# Carcass [![GitHub](https://img.shields.io/github/license/kokhans/carcass?style=flat-square)](LICENSE)

**Carcass** is a free, open-source, community-driven infrastructure framework built on **.NET 11** for modern, maintainable .NET applications.

## Features

### Modular architecture

Applications can reference only the packages they need. Every module ships with dependency-injection extensions in the `Microsoft.Extensions.DependencyInjection` namespace.

### Data access and domain modeling

- **Entity Framework Core** session abstraction, synchronous and asynchronous audit interception, soft deletes, composite key audit serialization, and model-builder helpers.
- **MongoDB** session abstraction with transaction-aware operations, soft-delete filtering, ObjectId validation, scoped lifetime defaults, and checkpoint/snapshot repositories.
- DDD, CQRS, and event-sourcing abstractions in `Carcass.Data.Core`.

### Multitenancy

Tenant resolution middleware with header, path, claim, composite, and host-based strategies, typed request features, tenant accessors, and an in-memory tenant store.

### Metadata

Thread-safe in-memory metadata storage with validation limits, tenant-scoped isolation, and conflict-aware ad-hoc metadata resolution.

### Serialization

Unified JSON and YAML provider abstractions with async stream APIs, real `TryDeserialize` semantics, value-type support, and invariant-culture `DateOnly`/`TimeOnly` converters.

### HTTP and real-time communication

ASP.NET Core user identity/claim helpers, CORS registration, SignalR hub publishers, and a server-side message dispatcher.

### Audit logging

Entity Framework Core audit entries capture created/updated/deleted operations, old and new values, correlation IDs, and transaction IDs.

### API documentation

Swagger/OpenAPI generation through Swashbuckle with a schema filter for excluding properties from generated schemas.

> Carcass does not bundle an authentication provider. It integrates with ASP.NET Core authentication and claims-based identity.

## Getting Started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- Visual Studio, JetBrains Rider, or Visual Studio Code

### Installation

```bash
dotnet add package Carcass.Core
```

Install additional modules as needed, for example:

```bash
dotnet add package Carcass.Http
dotnet add package Carcass.Multitenancy.Core
dotnet add package Carcass.Data.EntityFrameworkCore
```

### Quick start

```csharp
using Carcass.Core;
using Carcass.Metadata;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassNullableUserIdAccessor();
services.AddCarcassNullableCorrelationIdAccessor();
services.AddCarcassInMemoryMetadataStore();
services.AddCarcassAdHocMetadataAccessor();

Result<string> result = await ResultExecutor.ExecuteAsync(
    async cancellationToken => await LoadValueAsync(cancellationToken),
    cancellationToken
);
```

More examples are available in [docs/packages.md](docs/packages.md) and [docs/getting-started.md](docs/getting-started.md).

## Packages

| Package | Description | Key registrations |
| --- | --- | --- |
| `Carcass.Core` | Core abstractions, accessors, `Result<T>`, helpers, and extensions | `AddCarcassNullableUserIdAccessor`, `AddCarcassNullableCorrelationIdAccessor`, `AddCarcassNullableTenantIdAccessor`, `AddCarcassDependencyStore<T>` |
| `Carcass.Http` | HTTP identity, claims, and CORS helpers for ASP.NET Core | `AddCarcassHttpUserIdentityProvider`, `AddCarcassHttpUserIdAccessor`, `AddCarcassCors` |
| `Carcass.Logging` | Logging adapter factory built on `Microsoft.Extensions.Logging` | `AddCarcassLoggerAdapterFactory` |
| `Carcass.Metadata` | Validated, tenant-aware metadata and ad-hoc metadata accessors | `AddCarcassInMemoryMetadataStore`, `AddCarcassAdHocMetadataAccessor` |
| `Carcass.Multitenancy.Core` | Tenant resolution, middleware, accessors, and stores | `AddCarcassMultitenancy<TTenant>`, `AddCarcassInMemoryTenantStore<TTenant>`, `AddCarcassTenantProvider<TTenant>` |
| `Carcass.Json.Core` | JSON provider abstractions | Implemented by provider packages |
| `Carcass.Json.SystemTextJson` | System.Text.Json provider and converters | `AddCarcassSystemTextJsonProvider` |
| `Carcass.Yaml.Core` | YAML provider abstractions | Implemented by provider packages |
| `Carcass.Yaml.YamlDotNet` | YamlDotNet provider | `AddCarcassYamlDotNetProvider` |
| `Carcass.Data.Core` | Data sessions, auditing, DDD/CQRS/event-sourcing abstractions | Used by data providers |
| `Carcass.Data.EntityFrameworkCore` | EF Core sessions, auditing, and model helpers | `AddCarcassEntityFrameworkCoreSession<TDbContext>`, `UseCarcassAudit` |
| `Carcass.Data.MongoDb` | MongoDB sessions plus checkpoint and snapshot repositories | `AddCarcassMongoDb`, `AddCarcassMongoDbSession`, `AddCarcassMongoDbCheckpointRepository`, `AddCarcassMongoDbSnapshotRepository` |
| `Carcass.SignalR` | Hub publishers and message dispatcher | `AddCarcassSignalRPublisher<TPublisher>`, `AddCarcassSignalRMessageDispatcher` |
| `Carcass.Swashbuckle` | Swagger/OpenAPI integration and schema filtering | `AddCarcassSwashbuckle` |

See [docs/packages.md](docs/packages.md) for per-package quickstarts and configuration guidance.

## Local NuGet

`scripts/NuGetPackAndPublish.ps1` restores, packs all `src` projects, and publishes the resulting packages with the cross-platform `dotnet nuget push` command.

```powershell
./scripts/NuGetPackAndPublish.ps1 -Version '<Version>'
```

- The default destination is the local `local-feed` directory.
- Pass `-Source <path-or-url>` to publish elsewhere.
- Pass `-ApiKey <key>` for remote sources that require an API key.
- Pass `-SkipRestore` to reuse an existing restore.

## Local Infrastructure

Start the PostgreSQL container using Docker Compose v2:

```powershell
./scripts/UpInfrastructure.ps1
# or start detached:
./scripts/UpInfrastructure.ps1 -Detached
```

## Repository Development

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet build Carcass.slnx -c Release --no-restore
dotnet test Carcass.slnx -c Release --no-build
```

CI restores in locked mode, verifies code style, builds with analyzers and warnings treated as errors, runs the test suite with coverage collection, and uploads the coverage report as an artifact.

## License

This project is licensed under the [MIT license](LICENSE).
