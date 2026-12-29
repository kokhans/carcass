# Carcass.Data.EntityFrameworkCore

`Carcass.Data.EntityFrameworkCore` implements the `Carcass.Data.Core` contracts for Entity Framework Core. It provides tenant isolation, audit entries, soft delete, transactional sessions, event sourcing, snapshots, checkpoints, outbox, inbox, schema configuration, query indexes, and storage health checks.

## Install

```bash
dotnet add package Carcass.Data.EntityFrameworkCore
```

The provider references `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Relational`, and `Microsoft.EntityFrameworkCore.Tools`.

## DbContext

```csharp
using Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;
using Microsoft.EntityFrameworkCore;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options)
    : EntityFrameworkCoreDbContext<OrdersDbContext>(options);
```

`EntityFrameworkCoreDbContext<TDbContext>` configures:

- Application entity configurations from the context assembly.
- Carcass support tables through `ApplyCarcassDataModel`.
- Soft-delete filters for `ISoftDeletableEntity`.
- Tenant filters for `ITenantifiableEntity`.
- Audit interception when `UseCarcassAudit` is configured.
- Tenant isolation interception and model cache keys.
- Schema selection from `TenantDataOptions`.

For custom constructor injection, use the overload accepting `TimeProvider`, `IUserIdAccessor`, `ISerializationProvider`, `ICorrelationIdAccessor`, `TenantDataOptions`, and `ITenantIdAccessor`.

## Registration

```csharp
using Carcass.Data.EntityFrameworkCore.Extensions;
using Microsoft.Extensions.DependencyInjection;

services.AddDbContext<OrdersDbContext>(options => options.UseSqlite(connectionString));
services.AddCarcassEntityFrameworkCoreSession<OrdersDbContext>();
services.AddCarcassEntityFrameworkCoreEventStore<OrdersDbContext>();
services.AddCarcassEntityFrameworkCoreSnapshotRepository<OrdersDbContext>();
services.AddCarcassEntityFrameworkCoreCheckpointRepository<OrdersDbContext>();
services.AddCarcassEntityFrameworkCoreOutboxStore<OrdersDbContext>();
services.AddCarcassEntityFrameworkCoreInboxStore<OrdersDbContext>();
```

| Registration                                                      | Lifetime | Contract                                                 |
| ----------------------------------------------------------------- | -------- | -------------------------------------------------------- |
| `AddCarcassEntityFrameworkCoreSession<TDbContext>`                | Scoped   | `IEntityFrameworkCoreSession`                            |
| `AddCarcassEntityFrameworkCoreEventStore<TDbContext>`             | Scoped   | `IEventStore`                                            |
| `AddCarcassEntityFrameworkCoreSnapshotRepository<TDbContext>`     | Scoped   | `ISnapshotRepository`                                    |
| `AddCarcassEntityFrameworkCoreCheckpointRepository<TDbContext>`   | Scoped   | `ICheckpointRepository`                                  |
| `AddCarcassEntityFrameworkCoreOutboxStore<TDbContext>`            | Scoped   | `IOutboxStore`                                           |
| `AddCarcassEntityFrameworkCoreInboxStore<TDbContext>`             | Scoped   | `IInboxStore`                                            |
| `AddCarcassEntityFrameworkCoreTenantDbContextFactory<TDbContext>` | Scoped   | `IEntityFrameworkCoreTenantDbContextFactory<TDbContext>` |

## Tenant Isolation

### Shared Database

- Entities implement `ITenantifiableEntity`.
- `TenantId` column stores the owner tenant.
- Global query filters and `TenantIsolationInterceptor` restrict reads, inserts, updates, and deletes.
- Add indexes that include `TenantId` for application query performance.

### Database per Tenant

- `TenantDataOptions` selects a connection string and database name.
- Resolve a context per tenant through `IEntityFrameworkCoreTenantDbContextFactory<TDbContext>`.
- Do not cache tenant contexts across requests.

### Schema per Tenant

- `TenantDataOptions.SchemaName` changes the default schema.
- Migrations and deployment run for each tenant schema.
- `TenantModelCacheKeyFactory` keeps model caches separate per tenant options.

`TenantIsolationInterceptor` assigns the current tenant on inserts, blocks tenant identifier changes, and rejects updates and deletes for entities outside the active tenant, including detached entities attached with `Update`.

## Audit and Soft Delete

```csharp
DbContextOptionsBuilder<OrdersDbContext> builder = new DbContextOptionsBuilder<OrdersDbContext>()
    .UseSqlite(connectionString);
builder.UseCarcassAudit(useAuditEntry: true, JsonColumnType.Jsonb);
builder.UseCarcassTenantDataOptions(TenantDataOptions.Create(
    "tenant-a",
    TenantIsolationMode.SharedDatabase,
    connectionString
));
```

`JsonColumnType` supports relational JSON storage choices. `AuditEntry` stores:

- `Id`, `TenantId`, `UserId`, `CorrelationId`
- `EntityName`, `PrimaryKey`
- `OperationType`
- `Timestamp`
- `OldValues`, `NewValues`, `Metadata`

`AuditInterceptor` captures changes, transaction identifiers, correlation, user, and tenant metadata. `AuditValueRedactor` redacts sensitive values before persistence.

`SoftDeleteInterceptor` converts deletes on `ISoftDeletableEntity` into `IsDeleted` updates and query filters exclude deleted rows.

## Sessions and Transactions

`EntityFrameworkCoreSession<TDbContext>` starts, commits, and rolls back `DbContext` transactions. It also exposes `SaveChangesAsync` and entity operations for identifiable entities.

```csharp
await session.ExecuteInTransactionAsync(
    async cancellationToken =>
    {
        await aggregateRepository.SaveAggregateAsync(order, cancellationToken);
        await outboxStore.AddAsync(message, cancellationToken);
    },
    cancellationToken
);
```

`ExecuteInTransactionAsync` uses the same scoped `DbContext` for the event store, snapshot repository, outbox store, and inbox store. The transaction commits only when all operations succeed.

## Event Store

`EntityFrameworkCoreEventStore<TDbContext>`:

- Reads the current maximum version for the tenant-scoped aggregate stream.
- Throws `EventStreamConcurrencyException` with aggregate type, aggregate identifier, expected version, actual version, and provider exception.
- Enriches event metadata from accessors and `TimeProvider`, rejects events assigned to another tenant, and applies tenant filters using the accessor or context `CurrentTenantId`.
- Persists `EventRecord` rows with `EventId`, aggregate metadata, event name, payload, timestamp, tenant, user, and correlation.
- Loads tenant-scoped events by aggregate type, aggregate identifier, and minimum version ordered by version.

`ApplyCarcassDataModel` configures:

- `carcass_events` table.
- Primary key `(AggregateType, AggregateId, Version)`.
- Unique `EventId` index.
- Required lengths for aggregate type, event type, payload, and metadata fields.

Standard history reads use the primary key and do not require a full table scan.

## Snapshots and Checkpoints

- `EntityFrameworkCoreSnapshotRepository<TDbContext>` stores `SnapshotRecord` keyed by aggregate key.
- `EntityFrameworkCoreCheckpointRepository<TDbContext>` stores `CheckpointRecord` keyed by group name and stream name.
- Snapshot schema version, payload, timestamp, interval, and tenant identifier are persisted.
- Snapshot policy and replay validation live in `EventSourcedAggregateRepository`.

## Outbox and Inbox

`EntityFrameworkCoreOutboxStore<TDbContext>`:

- Stores `OutboxRecord` with payload, types, tenant, user, correlation, idempotency key, timestamps, attempts, last error, next attempt, lease, and dead-letter state.
- Treats duplicate identifiers and idempotency keys idempotently only when the duplicate row exists after a failed write; other write failures propagate.
- Claims pending messages atomically with leases ordered by occurrence time.
- Reads pending messages for backlog inspection and marks processed, failed, or dead-lettered messages and saves changes.

`EntityFrameworkCoreInboxStore<TDbContext>` stores processed message identifiers, duplicate detection state, and processing leases. Expired unprocessed claims can be reclaimed after a crash, while non-duplicate write failures propagate.

`ApplyCarcassDataModel` configures:

- `carcass_outbox` with unique idempotency key index.
- `carcass_outbox` processing index on `(ProcessedAt, DeadLetteredAt, NextAttemptAt)` and a `LockedUntil` index.
- `carcass_inbox` keyed by message identifier with a `LockedUntil` index.

## Model Builder Extensions

- `ApplySnakeCaseNamingConvention()`: snake_case table, column, key, foreign key, and index names.
- `DeleteAspNetPrefix()`: removes the `AspNet` table prefix.
- `ApplyIsDeletedQueryFilter()`: filters soft-deletable entities.
- `ApplyEntityConfigurations(Assembly)`: applies `IEntityTypeConfiguration<T>` implementations.
- `ApplyTenantQueryFilter(ITenantDbContext)`: applies tenant filters.
- `ApplyCarcassDataModel()`: configures Carcass support tables.

## Health Check

```csharp
using Carcass.Data.EntityFrameworkCore.HealthChecks;
using Microsoft.Extensions.DependencyInjection;

services.AddHealthChecks()
    .AddCheck<EntityFrameworkCoreStorageHealthCheck<OrdersDbContext>>("storage");
```

`EntityFrameworkCoreStorageHealthCheck<TDbContext>` calls `CanConnectAsync` and maps failures to `Unhealthy` with exceptions attached.

## Testing

The repository uses SQLite in-memory connections with `Microsoft.EntityFrameworkCore.Sqlite`. The EF Core InMemory provider is not referenced. Tests cover tenant filters, detached cross-tenant updates, event metadata and tenant isolation, snapshots, concurrency conflicts, outbox retries, leases, dead-lettering, non-duplicate write failures, inbox duplicates, expired claim recovery, health checks, and model indexes.

## Limits and Checklist

- Applications own migrations and model configuration, including outbox lease and dead-letter fields and inbox lease fields.
- Production database providers must be configured by the application.
- Do not use the same tenant-scoped context for cross-tenant administrative work.
- Add tenant-aware indexes for application tables.
- Keep transaction scope to one scoped context.
- Test both committed and rolled-back provider transactions.

