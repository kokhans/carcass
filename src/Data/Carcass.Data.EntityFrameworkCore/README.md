# Carcass.Data.EntityFrameworkCore

Entity Framework Core provider for Carcass data contracts with tenant isolation, automatic filters, audit v2, soft delete, transactional sessions, event sourcing, snapshots, checkpoints, outbox, and inbox support.

## Installation

```bash
dotnet add package Carcass.Data.EntityFrameworkCore
```

## Quickstart

```csharp
using Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    TimeProvider timeProvider,
    IUserIdAccessor userIdAccessor,
    ISerializationProvider serializationProvider,
    ICorrelationIdAccessor correlationIdAccessor,
    TenantDataOptions? tenantDataOptions = null,
    ITenantIdAccessor? tenantIdAccessor = null
) : EntityFrameworkCoreDbContext<AppDbContext>(
    options,
    timeProvider,
    userIdAccessor,
    serializationProvider,
    correlationIdAccessor,
    tenantDataOptions,
    tenantIdAccessor
)
{
    public DbSet<Order> Orders => Set<Order>();
}
```

Configure the context with audit and tenant options:

```csharp
using Carcass.Data.EntityFrameworkCore.Extensions;

DbContextOptionsBuilder<AppDbContext> builder = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlite(connection);
builder.UseCarcassAudit(useAuditEntry: true, JsonColumnType.Jsonb);
builder.UseCarcassTenantDataOptions(TenantDataOptions.Create(
    "tenant-a",
    TenantIsolationMode.SharedDatabase,
    "DataSource=:memory:"
));
DbContextOptions<AppDbContext> options = builder.Options;
```

## Dependency Injection

Register the DbContext and the required services with dependency injection.

```csharp
using System.Text.Json;
using Carcass.Core.Accessors.CorrelationId;
using Carcass.Core.Accessors.UserId;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Tenancy;
using Carcass.Data.Core.Tenancy.Abstracts;
using Carcass.Data.EntityFrameworkCore.Extensions;
using Microsoft.Extensions.DependencyInjection;

services.AddScoped<AppDbContext>(serviceProvider =>
{
    ITenantDataOptionsProvider tenantOptions = serviceProvider.GetRequiredService<ITenantDataOptionsProvider>();
    TenantDataOptions currentOptions = tenantOptions.GetCurrent();
    DbContextOptionsBuilder<AppDbContext> builder = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite(currentOptions.ConnectionString)
        .UseCarcassTenantDataOptions(currentOptions);
    return new AppDbContext(
        builder.Options,
        serviceProvider.GetRequiredService<TimeProvider>(),
        serviceProvider.GetRequiredService<IUserIdAccessor>(),
        serviceProvider.GetRequiredService<ISerializationProvider>(),
        serviceProvider.GetRequiredService<ICorrelationIdAccessor>(),
        currentOptions,
        serviceProvider.GetRequiredService<ITenantIdAccessor>()
    );
});

services.AddCarcassEntityFrameworkCoreSession<AppDbContext>();
services.AddCarcassEntityFrameworkCoreEventStore<AppDbContext>();
services.AddCarcassEntityFrameworkCoreSnapshotRepository<AppDbContext>();
services.AddCarcassEntityFrameworkCoreCheckpointRepository<AppDbContext>();
services.AddCarcassEntityFrameworkCoreOutboxStore<AppDbContext>();
services.AddCarcassEntityFrameworkCoreInboxStore<AppDbContext>();
services.AddCarcassEntityFrameworkCoreTenantDbContextFactory<AppDbContext>(
    tenantOptions =>
    {
        DbContextOptionsBuilder<AppDbContext> builder = new();
        builder.UseSqlite(tenantOptions.ConnectionString!);
        builder.UseCarcassTenantDataOptions(tenantOptions);
        return builder.Options;
    },
    options => new AppDbContext(
        options,
        TimeProvider.System,
        new NullableUserIdAccessor(),
        new SystemTextJsonProvider(new JsonSerializerOptions()),
        new NullableCorrelationIdAccessor(),
        options.FindTenantDataOptionsExtension()?.Options
    )
);
```

## Tenant Isolation

- `TenantDataOptions.IsolationMode` supports shared database with a tenant column, database per tenant, and schema per tenant.
- `EntityFrameworkCoreTenantDbContextFactory<TDbContext>` creates contexts from tenant data options.
- `TenantDataOptionsExtension` participates in the Entity Framework Core model cache key so schema changes produce separate models.
- `ApplyTenantQueryFilter` applies global tenant query filters to entities implementing `ITenantifiableEntity`.
- `TenantIsolationInterceptor` assigns the current tenant on inserts, blocks tenant identifier changes, and rejects updates and deletes for entities outside the active tenant, including detached entities attached with `Update`.
- `UseCarcassTenantDataOptions` attaches tenant data options to a context.
- Use a separate administrative context without a tenant accessor for explicit cross-tenant maintenance.

## Audit and Soft Delete

- `UseCarcassAudit` enables audit entry generation and selects JSON column storage with `JsonColumnType`.
- `AuditInterceptor` captures created, updated, and deleted values, composite primary keys, transaction identifiers, correlation identifiers, user identifiers, and tenant identifiers.
- `AuditValueRedactor` redacts sensitive property values before they reach audit entries.
- `SoftDeleteInterceptor` converts deletes into `IsDeleted` updates and global query filters exclude deleted rows without requiring audit configuration.

## Event Sourcing, Outbox, and Inbox

- `EntityFrameworkCoreEventStore<TDbContext>` enforces optimistic concurrency on event streams, applies tenant filters using the tenant accessor or context `CurrentTenantId`, rejects events assigned to another tenant, persists complete event metadata (`EventId`, aggregate type and identifier, version, timestamp, tenant, user, and correlation), and throws `EventStreamConcurrencyException` with conflict details.
- `EntityFrameworkCoreSnapshotRepository<TDbContext>` and `EntityFrameworkCoreCheckpointRepository<TDbContext>` persist snapshots and checkpoints with tenant metadata. The aggregate repository applies `SnapshotPolicy`, validates snapshot versions, and replays only the tail after a snapshot.
- `EntityFrameworkCoreOutboxStore<TDbContext>` stores messages with tenant, user, correlation, idempotency, attempt, error, next-attempt, lease, and dead-letter metadata. It claims batches atomically with leases, treats duplicate message identifiers and idempotency keys idempotently only when the duplicate row exists, and propagates other write failures.
- `EntityFrameworkCoreInboxStore<TDbContext>` provides idempotent message deduplication with processing leases. A crash leaves an unprocessed claim that becomes reclaimable after lease expiry, while non-duplicate write failures propagate.
- `ApplyCarcassDataModel` configures the Carcass support tables for events, snapshots, checkpoints, outbox, and inbox. The event table primary key is `(AggregateType, AggregateId, Version)`, `EventId` has a unique index, outbox has a unique idempotency key index, outbox processing uses the `(ProcessedAt, DeadLetteredAt, NextAttemptAt)` and `LockedUntil` indexes, and inbox uses a `LockedUntil` index. Standard aggregate history reads use the event stream primary key and require no full scan.
- `ModelBuilderExtensions` also provides snake_case naming, `AspNet` prefix removal, soft-delete filters, tenant filters, and configuration scanning.

## Health Checks and Telemetry

`EntityFrameworkCoreStorageHealthCheck<TDbContext>` calls `CanConnectAsync` and returns `Healthy` or `Unhealthy` with cancellation support. Register it with `AddHealthChecks` for readiness checks.

Event appends, outbox processing, and inbox handling emit `Carcass.Data` activities and metrics defined by `CarcassDataTelemetry`. `OutboxHealthCheck` can be registered from `Carcass.Data.Core` to report outbox backlog thresholds.

## Configuration and Migrations

Tenant context configuration comes from `TenantDataOptions`. Schema per tenant changes the default database schema; create migrations and apply them for each tenant schema as part of deployment. Shared database isolation adds a `TenantId` column to tenant entities and requires indexes that include `TenantId`. Outbox lease and dead-letter fields (`LockedUntil`, `LockOwner`, `DeadLetteredAt`) and inbox `LockedUntil` require application migrations when upgrading existing databases.

## Limitations

- The application owns migrations and model configuration. Carcass does not generate or apply migrations automatically.
- SQLite is used in the test suite with in-memory connections. Production database providers must be configured by the application.
- Tenant filters apply to `ITenantifiableEntity` types. Support entities use their own repository-level tenant filters.
- Global tenant filters require the current tenant accessor or `TenantDataOptions`. Do not reuse a tenant context for administrative cross-tenant work.
- Entity Framework Core InMemory is not supported by the test project; use SQLite in-memory connections for deterministic tests.
- Transactional event and outbox writes require one scoped `DbContext` and `EntityFrameworkCoreSession`; do not resolve separate contexts for one transaction.
