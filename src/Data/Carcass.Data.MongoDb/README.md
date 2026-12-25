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
services.AddCarcassMongoDbUnitOfWork();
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
- `AddCarcassMongoDbUnitOfWork`, `AddCarcassMongoDbEventStore`, `AddCarcassMongoDbOutboxStore`, and `AddCarcassMongoDbInboxStore` register Carcass data contracts.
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
- `MongoDbEventStore` stores event streams with optimistic concurrency and tenant identifiers.
- `MongoDbSnapshotRepository` and `MongoDbCheckpointRepository` store snapshots and checkpoints.
- `MongoDbOutboxStore` persists outbox messages and retries with attempt tracking.
- `MongoDbInboxStore` provides idempotent message handling.
- `MongoDbUnitOfWork` delegates transaction state to `IMongoDbSession` and exposes a non-empty transaction identifier while a transaction is active.

## Limitations

- Schema-per-tenant isolation is not supported. Use database-per-tenant or collection prefixes.
- MongoDB transactions require a replica set or sharded cluster deployment.
- The provider performs no automatic index creation or schema migration. Define indexes and initialization in application code.
- Tenant-aware documents require an ambient tenant scope. Without one, tenant queries and writes throw `InvalidOperationException`.
- Administrative cross-tenant work must run through explicitly configured sessions without tenant-aware document types.

## Related Packages

- [Carcass.Data.Core](../Carcass.Data.Core/README.md)
- [Carcass.Multitenancy.Core](../../Multitenancy/Carcass.Multitenancy.Core/README.md)
- [Packages and Dependency Injection](../../../docs/packages.md)
