# Data Providers

`Carcass.Data.Core` defines provider-neutral contracts. `Carcass.Data.EntityFrameworkCore` and `Carcass.Data.MongoDb` implement them with provider-specific isolation, transactions, storage models, indexes, and health checks.

## Provider Comparison

| Capability                | Entity Framework Core                               | MongoDB                                              |
| ------------------------- | --------------------------------------------------- | ---------------------------------------------------- |
| Session contract          | `IEntityFrameworkCoreSession`                       | `IMongoDbSession`                                    |
| Transaction boundary      | `DbContext` transaction                             | MongoDB client session transaction                   |
| Shared database isolation | Tenant columns and query filters                    | Tenant metadata and collection prefixes              |
| Database per tenant       | Tenant-specific connection/database                 | Tenant-specific database                             |
| Schema per tenant         | Supported                                           | Not supported                                        |
| Event store               | `carcass_events`                                    | `carcass_events` collection                          |
| Event stream key          | `(AggregateType, AggregateId, Version)` primary key | Unique `(AggregateType, AggregateId, Version)` index |
| Event identifier index    | Unique `EventId` index                              | Unique `EventId` index                               |
| Outbox                    | `carcass_outbox` table                              | `carcass_outbox` collection                          |
| Inbox                     | `carcass_inbox` table                               | `carcass_inbox` collection                           |
| Snapshots                 | `carcass_snapshots` table                           | Snapshot collection                                  |
| Checkpoints               | `carcass_checkpoints` table                         | Checkpoint collection                                |
| Audit                     | `AuditEntry` table and interceptor                  | Auditable document fields and session preparation    |
| Health check              | `CanConnectAsync`                                   | Database `ping`                                      |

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

## MongoDB Provider

### Registration

```csharp
using Carcass.Data.MongoDb.Options;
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

`MongoDbOptions` binds `ConnectionString`, `DatabaseName`, and optional `CollectionPrefix` from `Carcass:MongoDb`.

### Session Model

`IMongoDbSession` combines:

- `IMongoDbReadSession`: get by identifier, query, ordered query with database-side sort and limit, and count.
- `IMongoDbWriteSession`: create, update, conditional replacement through `TryReplaceAsync`, delete, and `EnsureIndexAsync`.
- `IMongoDbTransactionSession`: transaction lifecycle and disposal.

`MongoDbSession` is scoped by default. It forwards the active transaction handle to every operation, prepares audit fields on create and update, protects tenant identifiers, and applies document soft-delete and tenant filters.

Do not share a session across concurrent tenants or requests.

### Tenant Isolation

- `DatabasePerTenant`: selects the tenant database and connection from `TenantDataOptions`.
- `SharedDatabase`: uses the default database and optional collection prefix.
- `SchemaPerTenant`: throws `NotSupportedException`.
- Tenant-aware documents implement `ITenantifiableDocument`; operations without an ambient tenant throw `InvalidOperationException`.

### Event Store and Indexes

`MongoDbEventStore` persists complete event metadata, filters event queries by the active tenant, rejects events assigned to another tenant, and throws `EventStreamConcurrencyException` with aggregate type, aggregate identifier, expected version, and actual version.

Create required indexes before relying on history reads:

```csharp
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.MongoDb.EventStores;

MongoDbEventStore eventStore =
    (MongoDbEventStore) scope.ServiceProvider.GetRequiredService<IEventStore>();
await eventStore.EnsureIndexesAsync(cancellationToken);
```

`EnsureIndexesAsync` creates:

- `ux_carcass_events_stream_version` on `(AggregateType, AggregateId, Version)`.
- `ux_carcass_events_event_id` on `EventId`.

The provider does not create these indexes automatically. Deploy them during startup or infrastructure initialization.

### Transactions

MongoDB multi-document transactions require a replica set or sharded cluster. Use one `IMongoDbSession` for the aggregate repository and outbox store inside `ExecuteInTransactionAsync`. `MongoDbEventStore` and `MongoDbOutboxStore` use the same session and transaction handle. Outbox pending queries sort and limit in MongoDB, outbox claims use conditional replacement leases, and inbox claims reclaim expired unprocessed records after a crash.

### Health Checks

```csharp
services.AddHealthChecks()
    .AddCheck<MongoDbStorageHealthCheck>("mongodb");
```

## Choosing a Provider

Choose Entity Framework Core when:

- The application needs relational constraints, migrations, and SQL query capabilities.
- Relational transaction behavior and schema-per-tenant isolation are required.
- EF Core model configuration and audit entries fit the domain.

Choose MongoDB when:

- The application uses document persistence and database-per-tenant or collection-prefix isolation.
- Operational tooling already runs a MongoDB replica set.
- Event and outbox documents fit the document model.

Both providers expose the same `Carcass.Data.Core` contracts. Application handlers should depend on `IAggregateRepository`, `IOutboxStore`, and provider-neutral sessions where possible, and on provider-specific sessions only when explicit transaction or query control is needed.

