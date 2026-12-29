# Data Providers

`Carcass.Data.Core` defines provider-neutral contracts. `Carcass.Data.EntityFrameworkCore` implements them with Entity Framework Core storage models, tenant isolation, transactions, indexes, and health checks.

## Entity Framework Core Provider

### DbContext Setup

Derive from `EntityFrameworkCoreDbContext<TDbContext>`:

```csharp
using Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;
using Microsoft.EntityFrameworkCore;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options)
    : EntityFrameworkCoreDbContext<OrdersDbContext>(options);
```

The base context applies:

- Entity configurations from the application assembly.
- Carcass support entities through `ApplyCarcassDataModel`.
- Soft-delete query filters.
- Tenant query filters for `ITenantifiableEntity`.
- Audit interception when `UseCarcassAudit` is configured.
- Tenant isolation interception and model cache keys.

### Registration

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

### Tenant Isolation Modes

- **Shared database:** tenant column and query filters; add `TenantId` indexes in application model configuration.
- **Database per tenant:** `TenantDataOptions` selects the connection and database.
- **Schema per tenant:** `TenantDataOptions.SchemaName` changes the default schema; migrations must run for each schema.

`TenantIsolationInterceptor` assigns the current tenant on inserts, blocks tenant identifier changes, and rejects updates and deletes for entities outside the active tenant, including detached entities attached with `Update`. `TenantModelCacheKeyFactory` includes tenant options so schema-specific models are cached separately.

### Audit and Soft Delete

```csharp
DbContextOptionsBuilder<OrdersDbContext> builder = new DbContextOptionsBuilder<OrdersDbContext>()
    .UseSqlite(connectionString);
builder.UseCarcassAudit(useAuditEntry: true, JsonColumnType.Jsonb);
```

`AuditInterceptor` records old values, new values, operation type, entity name, primary key, user, tenant, correlation, and transaction metadata. `AuditValueRedactor` removes sensitive values before persistence. `SoftDeleteInterceptor` converts deletes on `ISoftDeletableEntity` into `IsDeleted` updates, and query filters exclude deleted rows.

### Transactional Event and Outbox Writes

Resolve `IAggregateRepository`, `IOutboxStore`, and `IEntityFrameworkCoreSession` from the same scope. `EntityFrameworkCoreSession` starts a `DbContext` transaction. `EntityFrameworkCoreEventStore` and `EntityFrameworkCoreOutboxStore` share that `DbContext`, so both save operations participate in the transaction.

```csharp
await session.ExecuteInTransactionAsync(
    async token =>
    {
        await repository.SaveAggregateAsync(order, token);
        await outboxStore.AddAsync(message, token);
    },
    cancellationToken
);
```

### Event History Queries and Indexes

`ApplyCarcassDataModel` configures:

- Primary key `(AggregateType, AggregateId, Version)` on `carcass_events`.
- Unique index on `EventId`.
- Unique index on `OutboxRecord.IdempotencyKey`.
- Index on `(ProcessedAt, DeadLetteredAt, NextAttemptAt)` and `LockedUntil` for pending outbox claims, plus `LockedUntil` on `carcass_inbox` for lease recovery.

Standard history reads filter by tenant, aggregate type, aggregate identifier, and version, then order by version. They use the stream primary key and do not require a full table scan.

### Health Checks

Register `EntityFrameworkCoreStorageHealthCheck<TDbContext>` to verify database connectivity:

```csharp
services.AddHealthChecks()
    .AddCheck<EntityFrameworkCoreStorageHealthCheck<OrdersDbContext>>("storage");
```

## Choosing a Provider

Use `Carcass.Data.EntityFrameworkCore` when the application needs relational constraints, migrations, SQL query capabilities, relational transaction behavior, or schema-per-tenant isolation.

Application handlers should depend on `IAggregateRepository`, `IOutboxStore`, and provider-neutral sessions where possible, and on `IEntityFrameworkCoreSession` when explicit transaction control is needed.

