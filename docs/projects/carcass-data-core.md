# Carcass.Data.Core

`Carcass.Data.Core` contains provider-neutral data contracts and domain primitives: DDD building blocks, transactional sessions, tenant data options, audit redaction, event sourcing, snapshots, checkpoints, outbox, inbox, specifications, health checks, and telemetry.

## Install

```bash
dotnet add package Carcass.Data.Core
```

The package has no persistence provider dependency. Applications use `Carcass.Data.EntityFrameworkCore` for Entity Framework Core persistence.

## Domain Primitives

Namespace `Carcass.Data.Core.Domain`:

- `IDomainEvent`: marker for domain facts.
- `Entity<TId>`: identity equality with transient handling.
- `AggregateRoot<TId>`: entity with uncommitted `DomainEvents`, `RaiseDomainEvent`, and `ClearDomainEvents`.
- `ValueObject`: structural equality over `GetEqualityComponents`.

See `docs/guides/domain-driven-design.md` for modeling examples.

## Event Sourcing

### Aggregate

`Aggregate` in `Carcass.Data.Core.EventSourcing.Aggregates.Abstracts`:

- `Guid Id`, `long Version`.
- `ReadOnlyCollection<IDomainEvent> DomainEvents`.
- `Apply(IDomainEvent)` updates state through `When`, increments version, and records the event.
- `Load(long version, IEnumerable<IDomainEvent>)` replays history without recording events.
- `ClearDomainEvents()` removes uncommitted events.

### Event Registration

`DomainEventTypeRegistry` stores explicit registrations by stable event name and CLR type.

```csharp
using System.Text.Json;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassEventSourcingDomainEvents();
services.AddCarcassDomainEvent<OrderPlaced>(
    "orders.order-placed",
    1,
    serializer: static (_, domainEvent) =>
        JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
    deserializer: static (_, payload) =>
        JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
);
```

Registration rules:

- Event name is non-empty and stable.
- Schema version is positive.
- CLR type implements `IDomainEvent`.
- Duplicate names or duplicate CLR types throw `InvalidOperationException`.
- Missing lookup throws `InvalidOperationException` with the requested key.
- The convenience overload without delegates uses reflection serialization and is annotated for trimming and AOT.

### Upgraders

- `IDomainEventUpgrader` transforms one event into a newer event type.
- `IDomainEventUpgraderFactory` resolves the keyed upgrader for the domain event type from the current scope.
- `IDomainEventUpgraderDispatcher` runs chain steps with cycle detection, max 64 steps, and contextual errors.
- `DomainEventUpgraderRegistrar` registers upgraders as keyed `IDomainEventUpgrader` services using native keyed dependency injection.

See `docs/guides/event-sourcing.md` for a complete upgrader example.

### Repository

`EventSourcedAggregateRepository` implements `IAggregateRepository`:

```csharp
public interface IAggregateRepository
{
    Task<TAggregate> LoadAggregateAsync<TAggregate>(Guid aggregateId, CancellationToken cancellationToken = default)
        where TAggregate : Aggregate, new();

    Task SaveAggregateAsync<TAggregate>(TAggregate aggregate, CancellationToken cancellationToken = default)
        where TAggregate : Aggregate, new();
}
```

`LoadAggregateAsync` loads a snapshot when enabled, validates snapshot compatibility, loads tail events, deserializes events, applies upgraders, and replays state.

`SaveAggregateAsync` serializes registered events, enriches metadata, appends with expected version, emits telemetry, clears uncommitted events, and applies `SnapshotPolicy`.

`SaveSnapshotAsync` writes an explicit snapshot when snapshots are enabled and a snapshot repository is configured.

### Snapshots and Checkpoints

- `SnapshotPolicy`: `Disabled` (default), `Explicit`, `Always`, and `Every(interval)`.
- `ISnapshot`: aggregate key, aggregate schema version, payload, timestamp, interval.
- `ISnapshotRepository`: load and save snapshots.
- `ICheckpoint`: stream name, committed position.
- `ICheckpointRepository`: load and save checkpoints.

## Sessions

- `ISession`: provider-neutral marker.
- `ITransactionalSession<TTransactionId>`: transaction identifier, active state, begin, commit, rollback.
- `IRelationDatabaseTransactionalSession<TTransactionId>`: adds isolation-level begin.
- `TransactionalSessionExtensions.ExecuteInTransactionAsync`: begins, executes, commits, rolls back on failure, and preserves the original exception.

```csharp
await session.ExecuteInTransactionAsync(
    async cancellationToken =>
    {
        await repository.SaveAggregateAsync(order, cancellationToken);
        await outboxStore.AddAsync(message, cancellationToken);
    },
    cancellationToken
);
```

## Tenant Data Options

`TenantDataOptions` describes:

- `TenantId`
- `IsolationMode`
- `ConnectionString`
- `DatabaseName`
- `SchemaName`
- `CollectionPrefix`

`TenantIsolationMode`: `SharedDatabase`, `DatabasePerTenant`, `SchemaPerTenant`.

`TenantDataOptions.Create` validates required values:

- `SharedDatabase` requires a connection string.
- `DatabasePerTenant` requires a connection string and database name.
- `SchemaPerTenant` requires a connection string and schema name.
- `CollectionPrefix` cannot be white space.

```csharp
services.AddCarcassTenantDataOptionsProvider(tenantId => TenantDataOptions.Create(
    tenantId,
    TenantIsolationMode.SharedDatabase,
    configuration.GetConnectionString("Default")!
));
```

`ITenantDataOptionsProvider` resolves options for a tenant or the current ambient tenant. Missing values and tenant mismatches throw `InvalidOperationException`.

## Outbox and Inbox

`OutboxMessage` fields:

- `Id`, `Type`, `Payload`
- `TenantId`, `UserId`, `CorrelationId`
- `IdempotencyKey`
- `OccurredAt`, `ProcessedAt`, `LockedUntil`, `LockOwner`, `DeadLetteredAt`
- `Attempts`, `LastError`, `NextAttemptAt`

`IOutboxStore`:

- `AddAsync`
- `GetPendingAsync`
- `ClaimPendingAsync`
- `MarkProcessedAsync`
- `MarkFailedAsync`
- `MarkDeadLetteredAsync`

`OutboxProcessingOptions` configures `MaxAttempts`, `LockDuration`, and `RetryDelay`. `OutboxProcessor.ProcessBatchAsync` claims pending messages with a unique lease owner, invokes a handler, marks success, schedules retry on failure, dead-letters messages that exhaust `MaxAttempts`, emits metrics, and records activity statuses.

`InMemoryOutboxStore` and `InMemoryInboxStore` are thread-safe and process-local.

`IInboxStore`:

- `TryBeginProcessingAsync`
- `MarkProcessedAsync`
- `MarkFailedAsync`

## Audit

- `AuditRedactionOptions`: enabled flag, replacement text, sensitive property names.
- `AuditValueRedactor`: redacts matching property values.
- `IAuditEntry<TId>`: audit entry contract.
- `IAuditEntryNotification`: notification contract for audit entries.
- `OperationType`: audit operation classification.

Provider packages persist audit entries and apply redaction before storage.

## Specifications

```csharp
using Carcass.Data.Core.Specifications;

Specification<Order> specification = new Specification<Order>()
    .Where(order => order.Status == "Placed")
    .Include(order => order.Customer)
    .OrderByDesc(order => order.PlacedAt)
    .Page(0, 20);

IQueryable<Order> query = dbContext.Orders
    .AsQueryable()
    .ApplySpecification(specification);
```

`ISpecification<T>` exposes criteria, includes, ordering, skip, and take. `QueryableSpecificationExtensions.ApplySpecification` applies the specification to an `IQueryable<T>`.

## Health Checks

`OutboxHealthCheck` inspects `IOutboxStore.GetPendingAsync`:

- Warning threshold default 100 pending messages.
- Failure threshold default 1000 pending messages.
- Healthy below warning.
- Degraded at or above warning.
- Unhealthy at or above failure or when the store throws.

```csharp
services.AddHealthChecks()
    .AddCheck<OutboxHealthCheck>("outbox");
```

## Telemetry

`CarcassDataTelemetry` defines:

- `ActivitySource` and `Meter` name `Carcass.Data`.
- Activities `event-store.append`, `outbox.process-batch`, `outbox.handle`.
- Event append, outbox, and inbox counters and histograms.
- Standard tags from `CarcassDataTelemetry`.

See `docs/guides/observability.md` for names and values.

## Failure Behavior

- Invalid tenant options throw `ArgumentException` or `InvalidOperationException`.
- Missing event registrations throw `InvalidOperationException`.
- Event upgrader cycles, overlong chains, null results, and failures throw `InvalidOperationException`.
- Snapshot validation failures throw `InvalidOperationException`.
- Stream version conflicts throw `EventStreamConcurrencyException`.
- Invalid aggregate identifiers throw `ArgumentException`.

## Limits

- This package performs no persistence by itself.
- In-memory outbox and inbox stores are not durable.
- The event store contract has no global ordering, subscription, or stream engine.
- Provider-specific SQL, indexes, migrations, and transactions belong to provider packages.

