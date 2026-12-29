# Carcass.Data.MongoDb

MongoDB provider for Carcass data contracts with tenant databases or collection prefixes, tenant filters, auto assignment, soft delete, audit parity, event sourcing, snapshots, checkpoints, outbox, and inbox support.

## Installation

```bash
dotnet add package Carcass.Data.MongoDb
```

## Quickstart

```csharp
using Carcass.Data.MongoDb.Options;

IMongoDbSession session = serviceProvider.GetRequiredService<IMongoDbSession>();
OrderDocument order = new() {Id = ObjectId.GenerateNewId(), Name = "first"};
await session.CreateAsync("orders", order);
IList<OrderDocument> orders = await session.QueryAsync<OrderDocument>("orders");
```

Configure MongoDB from the `Carcass:MongoDb` section:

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

## Dependency Injection

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassMongoDb(configuration);
services.AddCarcassMongoDbSession();
services.AddCarcassMongoDbEventStore();
services.AddCarcassMongoDbSnapshotRepository();
services.AddCarcassMongoDbCheckpointRepository();
services.AddCarcassMongoDbOutboxStore();
services.AddCarcassMongoDbInboxStore();
services.AddCarcassTenantDataOptionsProvider(tenantId => TenantDataOptions.Create(
    tenantId,
    TenantIsolationMode.DatabasePerTenant,
    configuration["Carcass:MongoDb:ConnectionString"]!,
    databaseName: $"carcass_{tenantId}"
));
services.AddCarcassMongoDbTenantSessionFactory();
```

- `AddCarcassMongoDb` registers `MongoClient` and `IMongoDatabase` from configuration.
- `AddCarcassMongoDbSession` registers `IMongoDbSession` with scoped lifetime by default.
- `AddCarcassMongoDbEventStore`, `AddCarcassMongoDbOutboxStore`, and `AddCarcassMongoDbInboxStore` register Carcass data contracts.
- `AddCarcassMongoDbSnapshotRepository` and `AddCarcassMongoDbCheckpointRepository` register snapshot and checkpoint repositories.
- `AddCarcassMongoDbTenantSessionFactory` registers the tenant session factory.

## Configuration

`MongoDbOptions` binds from the `Carcass:MongoDb` section and defines `ConnectionString`, `DatabaseName`, and optional `CollectionPrefix`. `MongoDbSessionOptions` carries per-session collection prefixes, accessors, and time provider configuration.

## Tenant Isolation

`MongoDbTenantSessionFactory` creates sessions from `TenantDataOptions`.

- `TenantIsolationMode.DatabasePerTenant` selects the configured database name for each tenant.
- `TenantIsolationMode.SharedDatabase` uses the default database and optionally applies `CollectionPrefix`.
- `TenantIsolationMode.SchemaPerTenant` is not supported by MongoDB and throws `NotSupportedException`.
- Tenant-aware documents implement `ITenantifiableDocument`. Reads, queries, counts, updates, deletes, and soft deletes apply the ambient tenant filter.
- `MongoDbSession.PrepareCreate` assigns the ambient tenant identifier and populated `CreatedAt` and `CreatedBy` audit fields for `IMongoDbAuditableDocument` documents.
- `MongoDbSession.PrepareUpdate` protects the tenant identifier from changes and updates `UpdatedAt` and `UpdatedBy`.
- `ISoftDeletableDocument` documents receive soft-delete query filters and delete operations convert into `IsDeleted` updates.

## Audit, Event Sourcing, Outbox, and Inbox

- `MongoDbSessionOptions` carries `CollectionPrefix`, `TenantIdAccessor`, `UserIdAccessor`, and `TimeProvider`.
- `MongoDbEventStore` stores event streams with optimistic concurrency, filters event queries by the active tenant, rejects events assigned to another tenant, includes complete event metadata (`EventId`, aggregate type and identifier, version, timestamp, tenant, user, and correlation), and returns rich `EventStreamConcurrencyException` details.
- `MongoDbEventStore.EnsureIndexesAsync` creates the unique `(AggregateType, AggregateId, Version)` index `ux_carcass_events_stream_version` and the unique `EventId` index `ux_carcass_events_event_id`. Call it during application startup or deployment before relying on event history reads.

```csharp
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.MongoDb.EventStores;

MongoDbEventStore eventStore = (MongoDbEventStore) scope.ServiceProvider.GetRequiredService<IEventStore>();
await eventStore.EnsureIndexesAsync(cancellationToken);
```

- `MongoDbSnapshotRepository` and `MongoDbCheckpointRepository` store snapshots and checkpoints. The aggregate repository applies `SnapshotPolicy`, validates snapshot versions, and replays only the tail after a snapshot.
- `MongoDbOutboxStore` persists outbox messages with tenant, user, correlation, idempotency, attempt, error, next-attempt, lease, and dead-letter metadata. Pending reads sort and limit in MongoDB, and claims use conditional replacement so concurrent workers cannot claim the same lease.
- `MongoDbInboxStore` provides idempotent message handling, duplicate metrics, and processing leases that recover expired unprocessed claims after a crash while propagating non-duplicate write failures.
- `IMongoDbSession` exposes `HasActiveTransaction`, `TransactionId`, `BeginTransactionAsync`, `CommitTransactionAsync`, `RollbackTransactionAsync`, `EnsureIndexAsync`, ordered queries through `QueryOrderedAsync`, and conditional replacement through `TryReplaceAsync` as the transaction and index boundary for MongoDB operations.
- The MongoDB provider emits `Carcass.Data` activities and metrics through `CarcassDataTelemetry`.

## Health Checks

`MongoDbStorageHealthCheck` pings the configured database and returns `Healthy` or `Unhealthy` with cancellation support. Register it with `AddHealthChecks` for readiness checks. `OutboxHealthCheck` from `Carcass.Data.Core` reports outbox backlog thresholds.

## Limitations

- Schema-per-tenant isolation is not supported. Use database-per-tenant or collection prefixes.
- MongoDB transactions require a replica set or sharded cluster deployment.
- The provider performs no automatic index creation or schema migration. Call `MongoDbEventStore.EnsureIndexesAsync` and deploy other indexes in application code.
- Tenant-aware documents require an ambient tenant scope. Without one, tenant queries and writes throw `InvalidOperationException`.
- Administrative cross-tenant work must run through explicitly configured sessions without tenant-aware document types.
