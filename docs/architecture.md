# Architecture

Carcass is a set of independent infrastructure building blocks. Applications compose the blocks they need through `Microsoft.Extensions.DependencyInjection`, configuration, and ASP.NET Core minimal APIs. Carcass does not own application structure, request dispatch, persistence schema, or deployment.

## Design Rules

- **Building blocks only:** Each package solves one infrastructure or modeling concern.
- **No platform layer:** Carcass does not provide a module kernel, plugin loader, mediator, BDD runner, projection daemon, or stream identifier engine.
- **Pay for what you use:** A package contains no dependency on an unrelated provider or application concern.
- **Explicit behavior:** Handlers, transactions, event serialization, tenant resolution, and projection loops are explicit application code.
- **Native .NET first:** Registration uses `IServiceCollection`, options use standard configuration binding, persistence uses provider abstractions, and HTTP uses ASP.NET Core primitives.
- **Final API surface:** Duplicate extension methods are removed, public members carry XML documentation, and package boundaries are enforced by guard tests.

## Package Dependency Direction

```mermaid
flowchart TD
    Core[Carcass.Core]
    Logging[Carcass.Logging]
    Metadata[Carcass.Metadata]
    MT[Multitenancy.Core]
    MTA[Multitenancy.AspNetCore]
    Http[Carcass.Http]
    OpenApi[Carcass.OpenApi]
    Data[Data.Core]
    EF[Data.EntityFrameworkCore]
    Mongo[Data.MongoDb]
    SignalR[Carcass.SignalR]

    Logging --> Core
    Metadata --> Core
    MT --> Core
    MTA --> MT
    Http --> Core
    Http --> Logging
    OpenApi --> Core
    Data --> Core
    EF --> Core
    EF --> Data
    Mongo --> Data
    SignalR --> Core
    SignalR --> Data
    SignalR --> MT
```

`Carcass.Core` has no Carcass project reference. Provider packages depend on `Carcass.Data.Core`, and Entity Framework Core and MongoDB never depend on each other.

## Application Composition

A typical application composes four layers:

1. **Domain layer:** Plain classes, records, optional DDD primitives, and domain events.
2. **Application layer:** Explicit command and query handlers, validation, transactions, and outbox records.
3. **API layer:** Minimal API endpoints, validation helpers, ProblemDetails mapping, OpenAPI metadata, authentication, and tenant resolution.
4. **Infrastructure layer:** Provider packages for Entity Framework Core or MongoDB, logging adapters, telemetry, health checks, and background workers.

The composition root registers only the packages the application uses.

```csharp
using System.Text.Json;
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Json.Providers;
using Microsoft.Extensions.DependencyInjection;

services.AddSingleton<ISerializationProvider>(_ =>
    new SystemTextJsonProvider(new JsonSerializerOptions())
);
services.AddCarcassLoggerAdapterFactory();
services.AddCarcassHttp();
services.AddCarcassOpenApi(options =>
{
    options.Title = "Orders API";
    options.Version = "1.0";
});
// Register application DbContexts, provider stores, handlers, and validation.
```

## HTTP Request Flow

```mermaid
sequenceDiagram
    participant Client
    participant Middleware as Carcass HTTP middleware
    participant Endpoint as Minimal API endpoint
    participant Validation as Validation helper
    participant Handler as Application handler
    participant Session as Transactional session
    participant Store as Event/outbox store

    Client->>Middleware: HTTP request
    Middleware->>Middleware: Correlation ID
    Middleware->>Middleware: Security headers
    Middleware->>Middleware: Telemetry activity
    Middleware->>Endpoint: Dispatch request
    Endpoint->>Validation: Validate request
    Validation-->>Endpoint: Validation problem or null
    Endpoint->>Handler: Handle command or query
    Handler->>Session: Begin transaction
    Handler->>Store: Append events and outbox message
    Session-->>Handler: Commit
    Handler-->>Endpoint: Result or identifier
    Endpoint-->>Client: HTTP response
```

When validation or a handler fails, `ExceptionHandlingMiddleware` and `CarcassProblemDetailsFactory` produce a stable `application/problem+json` response. The response includes `traceId` and `correlationId` extension values when available.

## Write Flow

1. The endpoint validates the request model with `ValidateAsync`.
2. The endpoint calls an explicit command handler.
3. The handler builds an aggregate and enforces domain invariants.
4. The handler opens one transaction through `ExecuteInTransactionAsync`.
5. The repository serializes registered domain events and appends them to the event stream.
6. The outbox store writes an integration message in the same transaction.
7. The transaction commits or rolls back as one unit.
8. `OutboxProcessor` claims pending messages with leases, records retries, and dead-letters messages that exhaust attempts.

## Read Flow

1. The endpoint calls an explicit query handler.
2. The handler reads an aggregate through `IAggregateRepository` or queries a read model through the provider.
3. The handler returns a plain response shape.
4. The endpoint writes the response with `Results.Ok`, `Created`, or `ToHttpResult` when the handler returned `Result<T>`.

## Background Flow

Background workers use a fresh DI scope per unit of work. The scope resolves the provider session, repository, stores, and handlers. Tenant work runs inside `ITenantScopeFactory<TTenant>.RunAsync`, and correlation and user accessors are provided by the scope or restored explicitly.

## Storage Model

| Concern      | Entity Framework Core                               | MongoDB                                           |
| ------------ | --------------------------------------------------- | ------------------------------------------------- |
| Sessions     | `IEntityFrameworkCoreSession`                       | `IMongoDbSession`                                 |
| Transactions | `DbContext.Database.BeginTransactionAsync`          | `IClientSessionHandle` transaction                |
| Events       | `carcass_events` with composite stream key          | `carcass_events` with unique stream/version index |
| Outbox       | `carcass_outbox` with idempotency key index         | `carcass_outbox` documents                        |
| Inbox        | `carcass_inbox` table                               | `carcass_inbox` collection                        |
| Snapshots    | `carcass_snapshots`                                 | snapshot collection                               |
| Checkpoints  | `carcass_checkpoints`                               | checkpoint collection                             |
| Audit        | `AuditEntry` table                                  | auditable documents                               |
| Health       | `EntityFrameworkCoreStorageHealthCheck<TDbContext>` | `MongoDbStorageHealthCheck`                       |

## Error and Observability Boundaries

- Domain invariant violations throw `DomainException` with a stable code and `DomainFailureKind`.
- Unexpected exceptions remain unhandled until the HTTP pipeline or application boundary maps them to `ProblemDetails`.
- `ActivitySource` names `Carcass.Http` and `Carcass.Data` carry HTTP, event, and outbox spans; inbox and outbox counters are recorded on `Meter`.
- `Meter` names `Carcass.Http` and `Carcass.Data` carry request, event, outbox, and inbox metrics.
- `LoggingScopeEnricher` adds only safe identifiers: `traceId`, `correlationId`, `tenantId`, and `userId`.

## Extension Points

Carcass exposes extension points only at real provider boundaries:

- Domain event serialization delegates for `System.Text.Json` source generation or custom formats.
- `IDomainEventUpgrader` implementations for historical event schemas.
- `IEventStore`, `ISnapshotRepository`, `ICheckpointRepository`, `IOutboxStore`, and `IInboxStore` for storage.
- `ITenantResolutionStrategy`, `ITenantStore<TTenant>`, and `ITenantOptions<TOptions>` for multitenancy.
- `ISerializationProvider` for non-`System.Text.Json` formats.
- ASP.NET Core middleware, filters, and transformers for application-specific policy.

