# Packages and Dependency Injection

Carcass packages are designed to be composed through `Microsoft.Extensions.DependencyInjection`. All dependency injection extension methods live in the `Microsoft.Extensions.DependencyInjection` namespace.

## Package Map

| Package                            | Purpose                                                                                               | Primary Registrations                                                                                                                                                                                                    |
| ---------------------------------- | ----------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Carcass.Core`                     | Core abstractions, accessors, results, JSON serialization, helpers, and extensions                    | `AddCarcassNullableUserIdAccessor`, `AddCarcassNullableCorrelationIdAccessor`, `AddCarcassNullableTenantIdAccessor`, `AddCarcassDependencyStore<T>`, `AddCarcassSystemTextJsonProvider`                                  |
| `Carcass.Http`                     | HTTP pipeline, identity, claims, CORS, correlation, ProblemDetails, health checks, and telemetry      | `AddCarcassHttp`, `UseCarcassHttp`, `MapCarcassHealthChecks`, `AddCarcassCors`, `AddCarcassHttpUserIdentityProvider`, `AddCarcassHttpUserIdAccessor`                                                                     |
| `Carcass.Logging`                  | Logger adapters, redaction, and safe enrichment scopes                                                | `AddCarcassLoggerAdapterFactory`                                                                                                                                                                                         |
| `Carcass.Metadata`                 | Validated, tenant-aware metadata and ad-hoc metadata                                                  | `AddCarcassInMemoryMetadataStore`, `AddCarcassAdHocMetadataAccessor`                                                                                                                                                     |
| `Carcass.Multitenancy.Core`        | Tenant model, ambient context, scopes, stores, options, and resolution contracts                      | `AddCarcassMultitenancy<TTenant>`, `AddCarcassInMemoryTenantStore<TTenant>`, `AddCarcassTenantProvider<TTenant>`                                                                                                         |
| `Carcass.Multitenancy.AspNetCore`  | ASP.NET Core strategies, middleware, request feature, and HTTP extensions                             | `AddCarcassMultitenancyAspNetCore<TTenant>`, `UseCarcassMultitenancy<TTenant>`                                                                                                                                           |
| `Carcass.Data.Core`                | Sessions, unit of work, tenant data options, audit, event sourcing, outbox, inbox, and specifications | `AddCarcassTenantDataOptionsProvider`, `AddCarcassInMemoryOutboxStore`, `AddCarcassInMemoryInboxStore`, `AddCarcassEventSourcedAggregateRepository`                                                                      |
| `Carcass.Data.EntityFrameworkCore` | Entity Framework Core provider with tenant isolation, audit, event sourcing, and outbox               | `AddCarcassEntityFrameworkCoreSession<TDbContext>`, `AddCarcassEntityFrameworkCoreUnitOfWork<TDbContext>`, `AddCarcassEntityFrameworkCoreEventStore<TDbContext>`, `AddCarcassEntityFrameworkCoreOutboxStore<TDbContext>` |
| `Carcass.Data.MongoDb`             | MongoDB provider with tenant isolation, audit, event sourcing, and outbox                             | `AddCarcassMongoDb`, `AddCarcassMongoDbSession`, `AddCarcassMongoDbTenantSessionFactory`, `AddCarcassMongoDbOutboxStore`                                                                                                 |
| `Carcass.OpenApi`                  | Native .NET 11 OpenAPI 3.2 documents, schemas, transformers, and UI index                             | `AddCarcassOpenApi`, `UseCarcassOpenApi`, `UseCarcassOpenApiUi`                                                                                                                                                          |
| `Carcass.SignalR`                  | Typed hubs, publishers, envelopes, tenant targeting, outbox dispatch, and metrics                     | `AddCarcassSignalR`, `AddCarcassSignalRTenant<TTenant>`, `AddCarcassSignalRPublisher<THub>`                                                                                                                              |

## Quickstarts

### Core Accessors, Results, and Serialization

```csharp
using System.Text.Json;
using Carcass.Core;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassNullableUserIdAccessor();
services.AddCarcassNullableCorrelationIdAccessor();
services.AddCarcassNullableTenantIdAccessor();
services.AddCarcassSystemTextJsonProvider(new JsonSerializerOptions(JsonSerializerDefaults.Web));

Result<int> parsed = Result<int>.Fail(failureReason: "Invalid input.");
Result<string> mapped = parsed.Map(value => value.ToString());
```

### Multitenancy

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Carcass.Multitenancy.AspNetCore.ResolutionStrategies;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.Stores;
using Microsoft.Extensions.DependencyInjection;

services
    .AddCarcassMultitenancyAspNetCore<MyTenant>()
    .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
    .WithTenantResolutionStrategy<ClaimTenantResolutionStrategy>()
    .WithTenantStore<InMemoryTenantStore<MyTenant>>()
    .WithTenantResolutionOptions(new TenantResolutionOptions
    {
        RequireTenant = true,
        RejectConflictingTenants = true
    });

app.UseCarcassMultitenancy<MyTenant>();
```

`Carcass.Multitenancy.Core` provides the tenant model, ambient `AsyncLocal` context, nested scopes, stores, options, and resolution contracts without an ASP.NET Core dependency. `Carcass.Multitenancy.AspNetCore` provides the HTTP strategies, middleware, request feature, and `HttpContext.GetTenant<TTenant>()` extension.

Register tenant options from a configuration section whose child keys are tenant identifiers:

```csharp
services
    .AddCarcassMultitenancyAspNetCore<MyTenant>()
    .WithTenantOptions<MyTenantOptions>(configuration, "Carcass:Multitenancy:Options");
```

`ITenantOptions<MyTenantOptions>.Get(tenantId)` binds the matching section and validates DataAnnotations constraints. Invalid or missing tenant options throw `InvalidOperationException` with the tenant identifier and validation details.

Use `ITenantScopeFactory<MyTenant>.RunAsync(tenant, action)` for background work. The ambient tenant is available during the work and is restored when the job completes, including nested and concurrent jobs.

### HTTP Pipeline, Results, and Claims

```csharp
using Carcass.Http.Options;
using Carcass.Http.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttp(configuration);
services.AddCarcassHttp(options => options.IncludeExceptionDetails = false);
services.AddCarcassCors(new CorsOptions
{
    AllowedOrigins = ["https://app.example.com"],
    AllowedHeaders = ["Authorization", "X-Tenant-Id"],
    AllowedMethods = ["GET", "POST"]
});

app.UseCarcassHttp();
app.MapCarcassHealthChecks();
```

`CarcassProblemDetailsFactory` maps exceptions and validation failures to deterministic status codes, and `Result<T>.ToHttpResult()` writes payloads or `application/problem+json` responses. `ClaimsPrincipalExtensions.HasPermission` supports exact claims, `*`, and prefix wildcards.

### OpenAPI

```csharp
using Carcass.OpenApi.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassOpenApi(configuration, options =>
{
    options.Documents =
    [
        new CarcassOpenApiDocumentOptions {Name = "v1", Title = "Orders API", Version = "1.0"},
        new CarcassOpenApiDocumentOptions {Name = "v2", Title = "Orders API", Version = "2.0"}
    ];
});

app.UseCarcassOpenApi();
app.UseCarcassOpenApiUi();
```

`Carcass.OpenApi` uses native `Microsoft.AspNetCore.OpenApi` with OpenAPI 3.2 defaults, XML documentation, `[Obsolete]` mapping, bearer security, tenant and correlation headers, schema conventions for `Result`, `ProblemDetails`, pagination, strongly typed identifiers, enums, unions, binary responses, and server-sent events. Document, operation, and schema transformer hooks are available on `CarcassOpenApiOptions`.

### Logging

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddLogging();
services.AddCarcassLoggerAdapterFactory(options =>
{
    options.Replacement = "[REDACTED]";
});
```

`LoggerAdapterFactory` wraps loggers with structured redaction. `LoggingScopeEnricher` adds safe correlation, tenant, and user identifiers to logging scopes without request bodies, tokens, or personal data.

### Metadata

```csharp
using Carcass.Metadata.Options;
using Carcass.Metadata.Validation;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassInMemoryMetadataStore();
services.AddCarcassAdHocMetadataAccessor();
services.AddSingleton<IMetadataValidator>(new MetadataValidator(new MetadataValidationOptions
{
    MaxKeyLength = 128,
    MaxStringValueLength = 4096
}));
```

When an `ITenantIdAccessor` is registered, metadata keys are automatically scoped to the current tenant and kept separate from global metadata.

### Data Core

```csharp
using Carcass.Data.Core.Tenancy;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassTenantDataOptionsProvider(tenantId => TenantDataOptions.Create(
    tenantId,
    TenantIsolationMode.SharedDatabase,
    configuration.GetConnectionString("Default")!
));
services.AddCarcassInMemoryOutboxStore();
services.AddCarcassInMemoryInboxStore();
services.AddCarcassEventSourcedAggregateRepository();
```

`Carcass.Data.Core` owns provider-neutral contracts for sessions, unit of work, tenant data options, audit redaction, event sourcing, snapshots, checkpoints, outbox, inbox, and query specifications.

### Entity Framework Core

```csharp
using Carcass.Data.EntityFrameworkCore.Extensions;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassEntityFrameworkCoreSession<MyDbContext>();
services.AddCarcassEntityFrameworkCoreUnitOfWork<MyDbContext>();
services.AddCarcassEntityFrameworkCoreEventStore<MyDbContext>();
services.AddCarcassEntityFrameworkCoreSnapshotRepository<MyDbContext>();
services.AddCarcassEntityFrameworkCoreCheckpointRepository<MyDbContext>();
services.AddCarcassEntityFrameworkCoreOutboxStore<MyDbContext>();
services.AddCarcassEntityFrameworkCoreInboxStore<MyDbContext>();

DbContextOptionsBuilder<MyDbContext> builder = new DbContextOptionsBuilder<MyDbContext>()
    .UseSqlite(connectionString);
builder.UseCarcassAudit(useAuditEntry: true, JsonColumnType.Jsonb);
```

`EntityFrameworkCoreDbContext<TDbContext>` applies tenant filters, tenant assignment, protected tenant updates, soft delete, audit v2 metadata, and support entities. Configure tenant isolation with `UseCarcassTenantDataOptions` or `AddCarcassEntityFrameworkCoreTenantDbContextFactory<TDbContext>`.

### MongoDB

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassMongoDb(configuration);
services.AddCarcassMongoDbSession();
services.AddCarcassMongoDbUnitOfWork();
services.AddCarcassMongoDbEventStore();
services.AddCarcassMongoDbSnapshotRepository();
services.AddCarcassMongoDbCheckpointRepository();
services.AddCarcassMongoDbOutboxStore();
services.AddCarcassMongoDbInboxStore();
services.AddCarcassMongoDbTenantSessionFactory();
```

`MongoDbSession` defaults to scoped lifetime, passes active transactions to every operation, applies soft-delete and tenant filters, and supports both `string` and `ObjectId` identifiers. Configure the connection string and database name in the `Carcass:MongoDb` configuration section.

### SignalR

```csharp
using Carcass.SignalR.Targeting;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassSignalR(options => options.ReceiveMethodName = "ReceiveMessage");
services.AddCarcassSignalRTenant<MyTenant>();
services.AddCarcassSignalRPublisher<OrdersHub>();
```

`IHubPublisher<THub>` publishes envelopes to all tenant connections, groups, users, connections, or exclusions. `CarcassHub` provides connection tracking and tenant group helpers, `TenantHubFilter<TTenant>` opens a tenant scope per invocation, and `HubOutboxDispatcher` dispatches outbox-backed publications.

## Related Guides

- [Getting Started](getting-started.md)
- [Releasing](releasing.md)
