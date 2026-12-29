# Carcass.Data.Core

Provider-neutral data contracts for optional DDD primitives, transactional sessions, tenant data options, audit, event sourcing, snapshots, checkpoints, outbox, inbox, health checks, telemetry, and query specifications.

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
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;

public sealed record OrderPlaced(Guid OrderId, string Status) : IDomainEvent;

public sealed class Order : Aggregate
{
    public string? Status { get; private set; }

    protected override void When(IDomainEvent @event)
    {
        if (@event is OrderPlaced placed)
            Status = placed.Status;
    }
}
```

## Domain Primitives

`Carcass.Data.Core.Domain` provides optional `Entity<TId>`, `AggregateRoot<TId>`, `ValueObject`, and `IDomainEvent` primitives without mandatory base classes, repository layers, or persistence dependencies. `Entity<TId>` supplies identity equality, `AggregateRoot<TId>` records uncommitted domain events, `ValueObject` supplies structural equality, and `IDomainEvent` is shared by state-based aggregates and event-sourced aggregates. Strongly typed identifiers wrap the documented `Guid` aggregate identifier for event stores.

## Dependency Injection

```csharp
using System.Text.Json;
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Snapshotting;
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
services.AddCarcassDomainEvent<OrderPlaced>(
    "orders.order-placed",
    1,
    serializer: static (_, domainEvent) => JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
    deserializer: static (_, payload) => JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
);
services.AddCarcassEventSourcingOptions(new EventSourcingOptions {SnapshotPolicy = SnapshotPolicy.Every(50)});
services.AddCarcassEventSourcingCapitalizedAggregateNameResolutionStrategy();
services.AddCarcassEventSourcedAggregateRepository();
```

- `AddCarcassTenantDataOptionsProvider` registers a scoped provider that resolves and validates tenant storage options from a factory.
- `AddCarcassInMemoryOutboxStore` and `AddCarcassInMemoryInboxStore` register thread-safe in-memory stores for development, tests, and single-process scenarios.
- `AddCarcassDomainEvent` registers an explicit stable event name, schema version, and typed serializer delegates. The overload without delegates is reflection-based and annotated for trimming and AOT analysis.
- `AddCarcassEventSourcingOptions` registers explicit snapshot behavior. Snapshots default to `SnapshotPolicy.Disabled`.
- `AddCarcassEventSourcedAggregateRepository` registers the repository that coordinates event streams and optional snapshots.
- `AddCarcassEventSourcingDomainEvents` registers the explicit domain event registry, upgrader factory, and upgrader dispatcher.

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

- `Aggregate` uses `IDomainEvent`, tracks `Version` and uncommitted `DomainEvents`, applies state through `When`, exposes `Apply`, `ClearDomainEvents`, and `Load`, and never requires event replay reflection.
- `DomainEventTypeRegistry` and `DomainEventTypeRegistration` resolve events only through explicit stable names, schema versions, and serializer delegates. Duplicate names, duplicate CLR types, and missing registrations fail explicitly.
- `DomainEventUpgraderDispatcher` resolves upgraders from the current scope, applies multi-step chains, preserves event identity, and rejects cycles, chains longer than 64 steps, null results, and upgrader failures.
- `IEventStore` provides optimistic concurrency through an expected stream version. `EventStreamConcurrencyException` exposes aggregate type, aggregate identifier, expected version, actual version, and an optional provider exception.
- `EventSourcedAggregateRepository` saves aggregate events with complete metadata, loads events and optional snapshots, validates snapshot compatibility, and applies the configured `SnapshotPolicy`.
- `OutboxProcessor` claims pending outbox messages with leases, schedules retry delays for failures, and dead-letters messages that exhaust `OutboxProcessingOptions.MaxAttempts`. `OutboxMessage` includes tenant, user, correlation, idempotency key, attempts, last error, next attempt time, lease, and dead-letter metadata.
- `IOutboxStore` exposes read-only pending inspection through `GetPendingAsync`, atomic lease claiming through `ClaimPendingAsync`, and explicit dead-letter transitions through `MarkDeadLetteredAsync`.
- `IInboxStore` provides idempotent message processing with `TryBeginProcessingAsync`, `MarkProcessedAsync`, and `MarkFailedAsync`.
- `ISpecification<T>` and `Specification<T>` support filtering, includes, ordering, and pagination.

## Health Checks and Telemetry

`OutboxHealthCheck` reports `Healthy`, `Degraded`, or `Unhealthy` from outbox reachability and backlog thresholds. The defaults are 100 pending messages for degraded and 1000 pending messages for unhealthy.

`CarcassDataTelemetry` defines the shared `Carcass.Data` activity source and meter. Activities are `event-store.append`, `outbox.process-batch`, and `outbox.handle`. Metrics cover event append duration, event count, append failures, outbox handler duration, processed, failed, retries, dead-lettered, backlog, inbox processed, and inbox duplicates. Tags are `carcass.aggregate_type`, `carcass.event_type`, `carcass.outbox_type`, `carcass.outcome`, `carcass.tenant_id`, and `carcass.correlation_id`.

## Limitations

- This package has no provider dependency and performs no persistence by itself.
- In-memory outbox and inbox stores are process-local and are not durable across restarts.
- Event upgraders, snapshot stores, and event stores are implemented by the application or a provider package.
- The reflection-based event registration overloads are not compatible with Native AOT or trimming. Use explicit serializer delegates backed by `JsonSerializerContext`.
