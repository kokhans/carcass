# Carcass.Data.MongoDb

`Carcass.Data.MongoDb` implements the `Carcass.Data.Core` contracts for MongoDB. It provides tenant-aware sessions, audit parity, soft delete, transactions, event sourcing, snapshots, checkpoints, outbox, inbox, index helpers, and storage health checks.

## Install

```bash
dotnet add package Carcass.Data.MongoDb
```

## Configuration

```json
{
    "Carcass": {
        "MongoDb": {
            "ConnectionString": "mongodb://localhost:27017",
            "DatabaseName": "carcass",
            "CollectionPrefix": ""
        }
    }
}
```

`MongoDbOptions` binds `ConnectionString`, `DatabaseName`, and optional `CollectionPrefix` from `Carcass:MongoDb`.

## Registration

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

| Registration                            | Lifetime             | Contract                        |
| --------------------------------------- | -------------------- | ------------------------------- |
| `AddCarcassMongoDb`                     | Singleton            | `MongoClient`, `IMongoDatabase` |
| `AddCarcassMongoDbSession`              | Scoped by default    | `IMongoDbSession`               |
| `AddCarcassMongoDbEventStore`           | Scoped               | `IEventStore`                   |
| `AddCarcassMongoDbSnapshotRepository`   | Singleton by default | `ISnapshotRepository`           |
| `AddCarcassMongoDbCheckpointRepository` | Singleton by default | `ICheckpointRepository`         |
| `AddCarcassMongoDbOutboxStore`          | Scoped               | `IOutboxStore`                  |
| `AddCarcassMongoDbInboxStore`           | Scoped               | `IInboxStore`                   |
| `AddCarcassMongoDbTenantSessionFactory` | Scoped               | `IMongoDbTenantSessionFactory`  |

## Session Model

`IMongoDbSession` combines:

- `IMongoDbReadSession`: get by identifier, query, ordered query with database-side sort and limit, and count.
- `IMongoDbWriteSession`: create, update, conditional replacement through `TryReplaceAsync`, delete, and `EnsureIndexAsync`.
- `IMongoDbTransactionSession`: transaction lifecycle and disposal.

`MongoDbSession`:

- Defaults to scoped lifetime and holds transaction state.
- Passes the active transaction handle to every operation.
- Applies tenant and soft-delete filters.
- Prepares audit fields on create and update.
- Protects tenant identifiers from changes.
- Supports both `ObjectId` and string identifiers.
- Throws `InvalidOperationException` for tenant-aware documents without an ambient tenant scope.

```csharp
using Carcass.Data.MongoDb.Sessions.Abstracts;
using MongoDB.Bson;

IMongoDbSession session = scope.ServiceProvider.GetRequiredService<IMongoDbSession>();
OrderDocument order = new() {Id = ObjectId.GenerateNewId(), Name = "first"};
await session.CreateAsync("orders", order);
IList<OrderDocument> orders = await session.QueryAsync<OrderDocument>("orders");
```

## Tenant Isolation

- `DatabasePerTenant`: selects the configured tenant database and connection.
- `SharedDatabase`: uses the default database and optional collection prefix.
- `SchemaPerTenant`: throws `NotSupportedException`.
- `ITenantifiableDocument`: tenant-aware documents.
- `ISoftDeletableDocument`: soft-delete documents.
- `IMongoDbAuditableDocument`: audit fields `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`.

`MongoDbTenantSessionFactory` creates sessions from `TenantDataOptions`.

## Audit and Soft Delete

`MongoDbSession.PrepareCreate` assigns:

- Ambient tenant identifier.
- `CreatedAt` through `TimeProvider`.
- `CreatedBy` from `IUserIdAccessor`.

`PrepareUpdate` protects the tenant identifier and updates `UpdatedAt` and `UpdatedBy`.

Soft-deletable documents receive query filters and delete operations become `IsDeleted` updates.

## Transactions

`IMongoDbSession` exposes `HasActiveTransaction`, `TransactionId`, `BeginTransactionAsync`, `CommitTransactionAsync`, `RollbackTransactionAsync`, and the overload accepting `ClientSessionOptions` and `TransactionOptions`.

MongoDB multi-document transactions require a replica set or sharded cluster.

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

Use one session for the aggregate repository and outbox store inside the transaction.

## Event Store and Indexes

`MongoDbEventStore` persists:

- `EventId`
- Aggregate type and identifier
- Version
- Stable event name
- Payload
- Occurred timestamp
- Tenant, user, and correlation identifiers

Event queries filter by the active tenant, events assigned to another tenant are rejected on append, and conflicts throw `EventStreamConcurrencyException` with expected and actual version details.

Call index creation during startup or deployment:

```csharp
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.MongoDb.EventStores;

MongoDbEventStore eventStore =
    (MongoDbEventStore) scope.ServiceProvider.GetRequiredService<IEventStore>();
await eventStore.EnsureIndexesAsync(cancellationToken);
```

Indexes:

- `ux_carcass_events_stream_version` on `(AggregateType, AggregateId, Version)`, unique.
- `ux_carcass_events_event_id` on `EventId`, unique.

The provider does not create these indexes automatically. Standard event history reads query by the active tenant, aggregate type, and aggregate identifier, filter by minimum version, and order by version.

## Snapshots and Checkpoints

- `MongoDbSnapshotRepository`: loads and saves snapshots by aggregate key using the snapshot name resolution strategy.
- `MongoDbCheckpointRepository`: persists checkpoint positions by group and stream.
- Snapshot schema version, payload, timestamp, interval, and tenant metadata round-trip through MongoDB documents.

## Outbox and Inbox

`MongoDbOutboxStore` persists `OutboxDocument` with:

- `Id`, `Type`, `Payload`
- Tenant, user, correlation
- Idempotency key
- Occurrence, processed, next attempt, locked until, and dead-lettered timestamps
- Lease owner, attempts, and last error

Pending reads use database-side ordering and limiting through `QueryOrderedAsync`; claims use conditional replacement through `TryReplaceAsync` so concurrent workers cannot claim the same lease. `MongoDbInboxStore` persists `InboxDocument` with a processing lease, emits duplicate and processed metrics, reclaims expired unprocessed claims after a crash, and propagates non-duplicate write failures.

Collections:

- `carcass_outbox`
- `carcass_inbox`
- `carcass_events`

Snapshot and checkpoint collection names use their repositories and naming strategies.

## Health Check

```csharp
using Carcass.Data.MongoDb.HealthChecks;
using Microsoft.Extensions.DependencyInjection;

services.AddHealthChecks()
    .AddCheck<MongoDbStorageHealthCheck>("mongodb");
```

`MongoDbStorageHealthCheck` runs a `ping` command against `IMongoDatabase` and reports `Healthy` or `Unhealthy` with exception details.

## Limits and Checklist

- Schema-per-tenant isolation is unsupported.
- Transactions require a replica set or sharded cluster.
- Create event indexes explicitly with `EnsureIndexesAsync`.
- Use an explicit tenant scope for tenant-aware documents.
- Do not share a session across requests or tenants.
- Use a fresh scope in background workers.
- Test duplicate delivery, transaction rollback, tenant isolation, and index creation.

