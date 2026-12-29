# Packages and Dependency Injection

Carcass packages are designed to be composed through `Microsoft.Extensions.DependencyInjection`. All dependency injection extension methods live in the `Microsoft.Extensions.DependencyInjection` namespace.

## Package Map

| Package                            | Purpose                                                                                                                                         | Primary Registrations                                                                                                                                                                                                                                                                   |
| ---------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Carcass.Core`                     | Core abstractions, accessors, results, JSON serialization, helpers, and extensions                                                              | `AddCarcassNullableUserIdAccessor`, `AddCarcassNullableCorrelationIdAccessor`, `AddCarcassNullableTenantIdAccessor`, `AddCarcassSystemTextJsonProvider`                                                                                                                                 |
| `Carcass.Http`                     | HTTP pipeline, identity, claims, CORS, correlation, validation helper, ProblemDetails mapping, health checks, and telemetry                     | `AddCarcassHttp`, `UseCarcassHttp`, `MapCarcassHealthChecks`, `AddCarcassCors`, `AddCarcassHttpUserIdentityProvider`, `AddCarcassHttpUserIdAccessor`                                                                                                                                    |
| `Carcass.Logging`                  | Logger adapters, redaction, and safe trace, tenant, user, and correlation scope enrichment                                                      | `AddCarcassLoggerAdapterFactory`                                                                                                                                                                                                                                                        |
| `Carcass.Metadata`                 | Validated, tenant-aware metadata and ad-hoc metadata                                                                                            | `AddCarcassInMemoryMetadataStore`, `AddCarcassAdHocMetadataAccessor`                                                                                                                                                                                                                    |
| `Carcass.Multitenancy.Core`        | Tenant model, ambient context, scopes, stores, options, and resolution contracts                                                                | `AddCarcassMultitenancy<TTenant>`, `AddCarcassInMemoryTenantStore<TTenant>`, `AddCarcassTenantProvider<TTenant>`                                                                                                                                                                        |
| `Carcass.Multitenancy.AspNetCore`  | ASP.NET Core strategies, middleware, request feature, and HTTP extensions                                                                       | `AddCarcassMultitenancyAspNetCore<TTenant>`, `UseCarcassMultitenancy<TTenant>`                                                                                                                                                                                                          |
| `Carcass.Data.Core`                | Domain primitives, sessions, tenant data options, audit, event sourcing, snapshots, outbox, inbox, health checks, telemetry, and specifications | `AddCarcassTenantDataOptionsProvider`, `AddCarcassDomainEvent<TEvent>`, `AddCarcassEventSourcingDomainEvents`, `AddCarcassEventSourcedAggregateRepository`, `AddCarcassInMemoryOutboxStore`, `AddCarcassInMemoryInboxStore`                                                             |
| `Carcass.Data.EntityFrameworkCore` | Entity Framework Core provider with tenant isolation, audit, event sourcing, snapshots, checkpoints, outbox, inbox, indexes, and health checks  | `AddCarcassEntityFrameworkCoreSession<TDbContext>`, `AddCarcassEntityFrameworkCoreEventStore<TDbContext>`, `AddCarcassEntityFrameworkCoreSnapshotRepository<TDbContext>`, `AddCarcassEntityFrameworkCoreOutboxStore<TDbContext>`, `AddCarcassEntityFrameworkCoreInboxStore<TDbContext>` |
| `Carcass.Data.MongoDb`             | MongoDB provider with tenant isolation, audit, event sourcing, snapshots, checkpoints, outbox, inbox, index helpers, and health checks          | `AddCarcassMongoDb`, `AddCarcassMongoDbSession`, `AddCarcassMongoDbEventStore`, `AddCarcassMongoDbSnapshotRepository`, `AddCarcassMongoDbOutboxStore`, `AddCarcassMongoDbInboxStore`, `AddCarcassMongoDbTenantSessionFactory`                                                           |
| `Carcass.OpenApi`                  | ASP.NET Core OpenAPI 3.2 documents, schemas, failure responses, transformers, and UI index                                                      | `AddCarcassOpenApi`, `UseCarcassOpenApi`, `UseCarcassOpenApiUi`                                                                                                                                                                                                                         |
| `Carcass.SignalR`                  | Typed hubs, publishers, envelopes, tenant targeting, outbox dispatch, and metrics                                                               | `AddCarcassSignalR`, `AddCarcassSignalRTenant<TTenant>`, `AddCarcassSignalRPublisher<THub>`                                                                                                                                                                                             |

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

`Result<T>` is reserved for expected, recoverable failures where callers must branch on the outcome. Domain methods throw for invariant violations, handlers return ordinary values unless an expected failure requires branching, and HTTP validation or unhandled exceptions use `ProblemDetails`.

### Multitenancy

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Carcass.Multitenancy.AspNetCore.ResolutionStrategies;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.ResolutionStrategies.Abstracts;
using Carcass.Multitenancy.Core.Stores;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

services
    .AddCarcassMultitenancyAspNetCore<MyTenant>()
    .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
    .WithTenantStore<InMemoryTenantStore<MyTenant>>()
    .WithTenantResolutionOptions(new TenantResolutionOptions
    {
        RequireTenant = true,
        RejectConflictingTenants = true
    });

services.AddSingleton<ITenantResolutionStrategy>(provider =>
    new ClaimTenantResolutionStrategy(
        provider.GetRequiredService<IHttpContextAccessor>(),
        "tenant_id"
    )
);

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

`CarcassProblemDetailsFactory` maps validation failures and `DomainException` values to deterministic status codes and problem shapes. `DomainFailureKind.Validation` maps to 400, `RuleViolation` to 422, `NotFound` to 404, `Conflict` to 409, and `Forbidden` to 403. `Result<T>.ToHttpResult()` writes payloads or `application/problem+json` responses when a handler explicitly returns `Result<T>`. `ValidationEndpointExtensions.ValidateAsync` validates request models with .NET 11 asynchronous validation and returns an `application/problem+json` validation result when invalid. `ClaimsPrincipalExtensions.HasPermission` supports exact claims, `*`, and prefix wildcards.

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

`Carcass.OpenApi` uses `Microsoft.AspNetCore.OpenApi` with OpenAPI 3.2 defaults, XML documentation, `[Obsolete]` mapping, bearer security, tenant and correlation headers, schema conventions for `Result`, `ProblemDetails`, pagination, strongly typed identifiers, enums, unions, binary responses, and server-sent events. `IncludeFailureResponses` defaults to true and adds 400, 409, and 422 `application/problem+json` responses with shared `ValidationProblemDetails` and `DomainProblemDetails` component schemas and examples to affected operations. Document, operation, and schema transformer hooks are available on `CarcassOpenApiOptions`.

### Logging

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddLogging();
services.AddCarcassLoggerAdapterFactory(options =>
{
    options.Replacement = "[REDACTED]";
});
```

`LoggerAdapterFactory` wraps loggers with structured redaction. `LoggingScopeEnricher` adds the current activity `traceId` and safe correlation, tenant, and user identifiers to logging scopes without request bodies, tokens, or personal data.

### Metadata

```csharp
using Carcass.Metadata.Options;
using Carcass.Metadata.Validation;
using Carcass.Metadata.Validation.Abstracts;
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
using System.Text.Json;
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Snapshotting;
using Carcass.Data.Core.Tenancy;
using Microsoft.Extensions.DependencyInjection;

services.AddSingleton<ISerializationProvider>(_ => new SystemTextJsonProvider(new JsonSerializerOptions()));
services.AddCarcassTenantDataOptionsProvider(tenantId => TenantDataOptions.Create(
    tenantId,
    TenantIsolationMode.SharedDatabase,
    configuration.GetConnectionString("Default")!
));
services.AddCarcassEventSourcingDomainEvents();
services.AddCarcassDomainEvent<OrderPlaced>(
    "orders.order-placed",
    1,
    serializer: static (_, domainEvent) => JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
    deserializer: static (_, payload) => JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
);
services.AddCarcassEventSourcingOptions(new EventSourcingOptions {SnapshotPolicy = SnapshotPolicy.Every(50)});
services.AddCarcassEventSourcedAggregateRepository();
services.AddCarcassInMemoryOutboxStore();
services.AddCarcassInMemoryInboxStore();
```

`Carcass.Data.Core` owns optional DDD primitives (`Entity<TId>`, `AggregateRoot<TId>`, `ValueObject`, `IDomainEvent`), provider-neutral session contracts, tenant data options, audit redaction, explicit event registration, event upgraders, snapshot policies, checkpoints, leased outbox and inbox processing, dead-letter transitions, `OutboxHealthCheck`, telemetry definitions, and query specifications. Snapshots default to `SnapshotPolicy.Disabled`.

### Entity Framework Core

```csharp
using Carcass.Data.EntityFrameworkCore.Extensions;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassEntityFrameworkCoreSession<MyDbContext>();
services.AddCarcassEntityFrameworkCoreEventStore<MyDbContext>();
services.AddCarcassEntityFrameworkCoreSnapshotRepository<MyDbContext>();
services.AddCarcassEntityFrameworkCoreCheckpointRepository<MyDbContext>();
services.AddCarcassEntityFrameworkCoreOutboxStore<MyDbContext>();
services.AddCarcassEntityFrameworkCoreInboxStore<MyDbContext>();

DbContextOptionsBuilder<MyDbContext> builder = new DbContextOptionsBuilder<MyDbContext>()
    .UseSqlite(connectionString);
builder.UseCarcassAudit(useAuditEntry: true, JsonColumnType.Jsonb);
```

`EntityFrameworkCoreDbContext<TDbContext>` applies tenant filters, tenant assignment, cross-tenant update and delete protection, soft delete, audit v2 metadata, and support entities. Configure tenant isolation with `UseCarcassTenantDataOptions` or `AddCarcassEntityFrameworkCoreTenantDbContextFactory<TDbContext>`. `ApplyCarcassDataModel` configures the event stream primary key `(AggregateType, AggregateId, Version)`, unique `EventId` indexes, and outbox and inbox lease indexes; standard aggregate history reads use the tenant-scoped stream key. Register `EntityFrameworkCoreStorageHealthCheck<TDbContext>` with `AddHealthChecks` for readiness checks.

### MongoDB

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassMongoDb(configuration);
services.AddCarcassMongoDbSession();
services.AddCarcassMongoDbEventStore();
services.AddCarcassMongoDbSnapshotRepository();
services.AddCarcassMongoDbCheckpointRepository();
services.AddCarcassMongoDbOutboxStore();
services.AddCarcassMongoDbInboxStore();
services.AddCarcassMongoDbTenantSessionFactory();
```

`MongoDbSession` defaults to scoped lifetime, passes active transactions to every operation, applies soft-delete and tenant filters, supports ordered queries and conditional replacement for claims, and supports both `string` and `ObjectId` identifiers. Configure the connection string and database name in the `Carcass:MongoDb` configuration section. Call `MongoDbEventStore.EnsureIndexesAsync` during startup or deployment to create the unique stream version index and unique event identifier index. Register `MongoDbStorageHealthCheck` with `AddHealthChecks` for readiness checks.

### SignalR

```csharp
using Carcass.SignalR.Targeting;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassSignalR(options => options.ReceiveMethodName = "ReceiveMessage");
services.AddCarcassSignalRTenant<MyTenant>();
services.AddCarcassSignalRPublisher<OrdersHub>();
```

`IHubPublisher<THub>` publishes envelopes to all tenant connections, groups, users, connections, or exclusions. `CarcassHub` provides connection tracking and tenant group helpers, `TenantHubFilter<TTenant>` opens a tenant scope per invocation, and `HubOutboxDispatcher` dispatches outbox-backed publications.

## Project Documents

- [Carcass.Core](projects/carcass-core.md)
- [Carcass.Http](projects/carcass-http.md)
- [Carcass.Logging](projects/carcass-logging.md)
- [Carcass.Metadata](projects/carcass-metadata.md)
- [Carcass.OpenApi](projects/carcass-openapi.md)
- [Carcass.SignalR](projects/carcass-signalr.md)
- [Carcass.Multitenancy.Core](projects/carcass-multitenancy-core.md)
- [Carcass.Multitenancy.AspNetCore](projects/carcass-multitenancy-aspnetcore.md)
- [Carcass.Data.Core](projects/carcass-data-core.md)
- [Carcass.Data.EntityFrameworkCore](projects/carcass-data-entityframeworkcore.md)
- [Carcass.Data.MongoDb](projects/carcass-data-mongodb.md)
- [Samples](projects/samples.md)
- [Tests](projects/tests.md)
