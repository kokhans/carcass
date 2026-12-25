# Carcass.Data.Core

Provider-neutral data contracts for transactional sessions, tenant data options, audit, event sourcing, snapshots, checkpoints, outbox, inbox, and query specifications.

## Installation

```bash
dotnet add package Carcass.Data.Core
```

## Quickstart

```csharp
using Carcass.Data.Core.Specifications;

Specification<Order> specification = new Specification<Order>()
    .Where(order => order.IsOpen)
    .OrderByDesc(order => order.CreatedAt)
    .Page(0, 20);

IQueryable<Order> query = context.Orders.AsQueryable().ApplySpecification(specification);
```

```csharp
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;

public sealed class Order : Aggregate
{
    public string? Status { get; private set; }

    protected override void When(object @event)
    {
        if (@event is OrderPlaced placed)
            Status = placed.Status;
    }
}
```

## Dependency Injection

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
services.AddCarcassEventSourcingDomainEvents();
services.AddCarcassEventSourcingCapitalizedAggregateNameResolutionStrategy();
services.AddCarcassEventSourcedAggregateRepository();
```

- `AddCarcassTenantDataOptionsProvider` registers a scoped provider that resolves and validates tenant storage options from a factory.
- `AddCarcassInMemoryOutboxStore` and `AddCarcassInMemoryInboxStore` register thread-safe in-memory stores for development, tests, and single-process scenarios.
- `AddCarcassEventSourcedAggregateRepository` registers the repository that coordinates event streams and optional snapshots.
- `AddCarcassEventSourcingDomainEvents` registers domain event location and upgrader services.

## Configuration

`TenantDataOptionsProvider` resolves and validates tenant storage options from the registered factory. The in-memory outbox and inbox stores require no configuration.

## Tenant Data Options

`TenantDataOptions` describes `ConnectionString`, `DatabaseName`, `SchemaName`, `CollectionPrefix`, and `IsolationMode`.

- `TenantIsolationMode.SharedDatabase` requires a connection string.
- `TenantIsolationMode.DatabasePerTenant` requires a connection string and database name.
- `TenantIsolationMode.SchemaPerTenant` requires a connection string and schema name.
- `TenantDataOptionsProvider.Get(tenantId)` and `GetCurrent()` validate missing values and mismatched tenant identifiers.

## Sessions

`ISession` marks a provider-neutral session. `ITransactionalSession<TTransactionId>` exposes `TransactionId`, `HasActiveTransaction`, `BeginTransactionAsync`, `CommitTransactionAsync`, and `RollbackTransactionAsync` for relational and NoSQL providers. `TransactionalSessionExtensions.ExecuteInTransactionAsync` begins a transaction, commits on success, rolls back on failure, and preserves the original failure when rollback also fails.

`IRelationDatabaseTransactionalSession<TTransactionId>` adds an isolation-level overload for relational providers. Provider-specific session contracts add persistence operations, such as `IEntityFrameworkCoreSession.SaveChangesAsync` and `IMongoDbSession` document operations.

## Audit

- `AuditRedactionOptions` controls which property name patterns are redacted, whether redaction is enabled, and the replacement text.
- `AuditValueRedactor` redacts matching values before audit values are persisted.
- Provider packages implement `IAuditEntry` persistence and metadata capture.

## Event Sourcing, Outbox, and Inbox

- `Aggregate` tracks `Version` and uncommitted history. `Apply` updates state, increments `Version`, and records history. `ClearHistory` removes persisted events.
- `IEventStore` provides optimistic concurrency through an expected stream version.
- `EventStreamConcurrencyException` signals version or duplicate-key conflicts.
- `EventSourcedAggregateRepository` saves aggregate history and loads aggregates from events and optional snapshots.
- `OutboxProcessor` processes pending outbox messages in batches and schedules retry delays for failures.
- `IInboxStore` provides idempotent message processing with `TryBeginProcessingAsync`, `MarkProcessedAsync`, and `MarkFailedAsync`.
- `ISpecification<T>` and `Specification<T>` support filtering, includes, ordering, and pagination.

## Limitations

- This package has no provider dependency and performs no persistence by itself.
- In-memory outbox and inbox stores are process-local and are not durable across restarts.
- Event upgrader and snapshot strategies must be implemented by the application or a provider package.

## Related Packages

- [Carcass.Data.EntityFrameworkCore](../Carcass.Data.EntityFrameworkCore/README.md)
- [Carcass.Data.MongoDb](../Carcass.Data.MongoDb/README.md)
- [Carcass.Multitenancy.Core](../../Multitenancy/Carcass.Multitenancy.Core/README.md)
- [Packages and Dependency Injection](../../../docs/packages.md)
