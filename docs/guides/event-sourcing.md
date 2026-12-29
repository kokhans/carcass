# Event Sourcing Contracts and Operations

Carcass event sourcing is provider-neutral and opt-in. `Carcass.Data.Core` defines aggregates, domain events, event stores, snapshots, checkpoints, upgraders, and the aggregate repository. `Carcass.Data.EntityFrameworkCore` and `Carcass.Data.MongoDb` implement persistence.

## Aggregate Events

`Aggregate` exposes `Id` as a `Guid`, a monotonic `Version`, uncommitted `DomainEvents`, `Apply`, `ClearDomainEvents`, `Load`, and the abstract `When` method.

```csharp
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;

public sealed record OrderPlaced(Guid OrderId, decimal Amount, string Currency) : IDomainEvent;

public sealed class Order : Aggregate
{
    public decimal Amount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public string Status { get; set; } = "New";

    public void Place(decimal amount, string currency)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        Apply(new OrderPlaced(Id, amount, currency));
    }

    protected override void When(IDomainEvent @event)
    {
        if (@event is OrderPlaced placed)
        {
            Amount = placed.Amount;
            Currency = placed.Currency;
            Status = "Placed";
        }
    }
}
```

`Apply` updates state through `When`, increments `Version`, and records the event in `DomainEvents`. `Load` replays persisted events without recording them as uncommitted. `ClearDomainEvents` runs after persistence. Strongly typed identifiers wrap the documented `Guid` aggregate identifier.

## Explicit Event Registration

Every event type has an explicit stable name, schema version, and serializer delegates. Replay resolves events only through `IDomainEventTypeRegistry`; it never calls `Type.GetType` or reads assembly-qualified type names.

```csharp
using System.Text.Json;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Sample.Orders.Domain;

DomainEventTypeRegistry registry = new();
registry.Register<OrderPlaced>(
    "orders.order-placed",
    1,
    serializer: static (_, domainEvent) =>
        JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
    deserializer: static (_, payload) =>
        JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
);
```

Use the four-argument `Register<TEvent>` overload or the matching `AddCarcassDomainEvent<TEvent>` overload with explicit delegates for source-generated and Native AOT applications.

`AddCarcassEventSourcingDomainEvents` registers the registry and upgrader services. `AddCarcassEventSourcedAggregateRepository` registers `IAggregateRepository`.

```csharp
using Carcass.Core.Serialization.Abstracts;
using Microsoft.Extensions.DependencyInjection;

services.AddSingleton<ISerializationProvider>(_ =>
    new SystemTextJsonProvider(new JsonSerializerOptions())
);
services.AddCarcassEventSourcingDomainEvents();
services.AddCarcassDomainEvent<OrderPlaced>(
    "orders.order-placed",
    1,
    serializer: static (_, domainEvent) =>
        JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
    deserializer: static (_, payload) =>
        JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
);
services.AddCarcassEventSourcedAggregateRepository();
```

Duplicate names, duplicate CLR event types, missing registrations, and invalid schema versions fail with explicit exceptions.

## Metadata

`StoredEvent` carries `EventId`, aggregate type, aggregate identifier, stream version, stable event name, payload, UTC timestamp through `TimeProvider`, and optional tenant, user, and correlation identifiers. The repository enriches missing metadata from `ITenantIdAccessor`, `IUserIdAccessor`, and `ICorrelationIdAccessor`. Provider stores persist and return the same fields.

## Upcasting

Register `IDomainEventUpgrader` implementations with `DomainEventUpgraderRegistrar`.

```csharp
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders;

new DomainEventUpgraderRegistrar()
    .AddDomainEventUpgrader<OrderPlacedV1, OrderPlacedV1ToV2Upgrader>()
    .Register(services);
```

`DomainEventUpgraderRegistrar.Register` registers each upgrader as a keyed `IDomainEventUpgrader` service keyed by its domain event type. `DomainEventUpgraderFactory` resolves the keyed service from the current scope, and `DomainEventUpgraderDispatcher` applies multi-step chains. It rejects cycles, chains longer than 64 steps, null results, and failing upgraders with contextual errors. Upgrading preserves the stored event identifier and metadata.

## Snapshots

`EventSourcingOptions.SnapshotPolicy` defaults to `SnapshotPolicy.Disabled`. Snapshots are opt-in.

| Policy                           | Behavior                                                                     |
| -------------------------------- | ---------------------------------------------------------------------------- |
| `SnapshotPolicy.Disabled`        | Does not load or write snapshots.                                            |
| `SnapshotPolicy.Explicit`        | Loads snapshots when configured and writes only through `SaveSnapshotAsync`. |
| `SnapshotPolicy.Always`          | Writes a snapshot after every save that appends events.                      |
| `SnapshotPolicy.Every(interval)` | Writes a snapshot at the configured event interval.                          |

```csharp
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Snapshotting;

services.AddCarcassEventSourcingOptions(new EventSourcingOptions
{
    SnapshotPolicy = SnapshotPolicy.Every(50)
});
```

Loading restores the snapshot state, validates its aggregate key, schema version, interval, and payload, and replays only events after the snapshot version. Snapshot version mismatches and broken tail continuity fail instead of returning partial state.

## Optimistic Concurrency

`IEventStore.AppendEventsAsync` receives the expected stream version. A version conflict throws `EventStreamConcurrencyException` with `AggregateType`, `AggregateId`, `ExpectedVersion`, `ActualVersion`, and an optional provider exception. Both providers report deterministic conflict details.

## Provider Transactions and Indexes

Use one scoped session when an event append and an outbox enqueue must commit or roll back together.

- Entity Framework Core stores events and outbox records in the same `DbContext`; `EntityFrameworkCoreSession` wraps the shared connection transaction. `ApplyCarcassDataModel` configures the event stream primary key `(AggregateType, AggregateId, Version)`, a unique `EventId` index, and outbox indexes for `IdempotencyKey`, `(ProcessedAt, DeadLetteredAt, NextAttemptAt)`, and `LockedUntil`. Standard aggregate history reads use the event stream key and require no full scan.
- MongoDB uses a client session transaction and requires a replica set or sharded cluster. `MongoDbEventStore.EnsureIndexesAsync` creates the unique `(AggregateType, AggregateId, Version)` index `ux_carcass_events_stream_version` and the unique `EventId` index `ux_carcass_events_event_id`. Call `EnsureIndexesAsync` during application startup or deployment before enabling event history traffic; the provider does not create indexes automatically.
- Standard history reads query by tenant, aggregate type, aggregate identifier, and minimum version ordered by version in both providers.
- Both providers filter event queries by the active tenant and reject events assigned to another tenant on append. Entity Framework Core uses the tenant accessor or context `CurrentTenantId`; MongoDB uses the tenant accessor.

## AOT and Trimming

Event registration delegates accept `JsonSerializerContext` type information and avoid reflection during replay. The reflection-based `Register<TEvent>(eventName)` and `AddCarcassDomainEvent<TEvent>(eventName)` overloads are annotated `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]` because they use the generic `ISerializationProvider` methods. Use explicit delegates for trimmed or Native AOT applications.

The `samples/Carcass.AotSmoke` project publishes with Native AOT and exercises event registration, source-generated serialization, dependency injection, and a minimal API endpoint. The `samples/Carcass.Sample.Orders` project demonstrates durable event storage, outbox enqueue, replay, and completion with SQLite.

## Aggregate Lifecycle

```mermaid
flowchart TD
    New[New aggregate with Id] --> Changed[Apply domain event]
    Changed --> Changed
    Changed --> Saved[SaveAggregateAsync]
    Saved --> Cleared[ClearDomainEvents]
    Existing[LoadAggregateAsync] --> Replaying[Deserialize and upgrade events]
    Replaying --> Restored[Replay through When]
    Restored --> Changed
```

Rules for aggregate methods:

- Every state transition goes through `Apply` or `Load`.
- `When` performs only state mutation. It does not query databases, call HTTP endpoints, or emit new events.
- `Apply` increments `Version` and records the event in `DomainEvents`.
- `Load` sets `Version` and applies historical events without adding to `DomainEvents`.
- `ClearDomainEvents` runs after persistence; `SaveAggregateAsync` calls it for the caller.

## Registration Process

```mermaid
flowchart TD
    A[Define record IDomainEvent] --> B[Add JsonSerializerContext entry]
    B --> C[Register event name version delegates]
    C --> D[AddCarcassEventSourcingDomainEvents]
    D --> E[Save aggregate]
    E --> F[Resolve registration by CLR type]
    F --> G[Serialize with delegate]
    G --> H[Store stable event name and payload]
```

Registration rules:

- Event names are stable storage keys. Renaming a CLR type does not require a data migration when the event name remains unchanged.
- Schema versions are positive integers and belong with the event name.
- One CLR type maps to one registration.
- Duplicate names or duplicate CLR types fail at registration time.
- Missing registrations fail during save or load with the event name and aggregate context.
- Serializer and deserializer delegates must round-trip the event payload without relying on runtime type lookup.

## Save Flow

1. `SaveAggregateAsync` checks cancellation, aggregate nullability, and identifier.
2. It captures pending events and computes the expected stream version.
3. It resolves each event registration by CLR type.
4. It serializes each event through the registration delegate.
5. It builds `StoredEvent` metadata for identifier, aggregate type, aggregate identifier, version, event name, payload, timestamp, tenant, user, and correlation.
6. It calls `IEventStore.AppendEventsAsync` with the expected version.
7. It records append metrics and activity status.
8. It clears uncommitted events.
9. It evaluates `SnapshotPolicy` and writes a snapshot when required.

If event store append fails, the aggregate keeps its pending events and the exception propagates. Concurrency failures surface as `EventStreamConcurrencyException`.

## Load Flow

1. `LoadAggregateAsync` validates the aggregate identifier.
2. It creates an empty aggregate with the identifier.
3. When snapshots are enabled and a snapshot exists, it validates the snapshot key, version, interval, and payload, restores the aggregate, and sets the next version.
4. It loads events from the stream starting at the next version.
5. It verifies version continuity for every stored event.
6. It deserializes each event through the registry.
7. It applies registered upgrader chains.
8. It calls `Load` with the final version and event sequence.
9. It returns the restored aggregate with no uncommitted events.

Snapshot validation and stream continuity prevent silent corruption. A version gap, mismatched snapshot key, or invalid payload throws `InvalidOperationException` with context.

## Upgrader Example

```csharp
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders.Abstracts;

public sealed record OrderPlacedV1(Guid OrderId, decimal Amount) : IDomainEvent;

public sealed record OrderPlaced(Guid OrderId, decimal Amount, string Currency) : IDomainEvent;

public sealed class OrderPlacedV1ToCurrentUpgrader : IDomainEventUpgrader
{
    public IDomainEvent UpgradeDomainEvent(IDomainEvent domainEvent)
    {
        if (domainEvent is not OrderPlacedV1 legacy)
            return domainEvent;

        return new OrderPlaced(legacy.OrderId, legacy.Amount, "USD");
    }
}

new DomainEventUpgraderRegistrar()
    .AddDomainEventUpgrader<OrderPlacedV1, OrderPlacedV1ToCurrentUpgrader>()
    .Register(services);
```

Register both old and current event types in `IDomainEventTypeRegistry`. Old payloads deserialize to `OrderPlacedV1`, the dispatcher runs the upgrader chain, and the current aggregate `When` method handles `OrderPlaced`. Multi-step chains are supported up to 64 steps; repeated types, null results, and upgrader exceptions produce explicit errors.

## Snapshot Operations

Creating a snapshot explicitly:

```csharp
EventSourcedAggregateRepository repository = new(
    eventStore,
    serializationProvider,
    eventTypeRegistry,
    snapshotRepository: snapshotRepository,
    options: new EventSourcingOptions {SnapshotPolicy = SnapshotPolicy.Explicit}
);

await repository.SaveSnapshotAsync(aggregate, cancellationToken);
```

Snapshot policy behavior:

- `Disabled` is the default. No snapshot is loaded or written.
- `Explicit` loads snapshots when configured and writes only through `SaveSnapshotAsync`.
- `Always` writes a snapshot after every save that appends events.
- `Every(50)` writes when the aggregate version reaches the interval or the pending event count reaches the interval.

Snapshots serialize the aggregate through `ISerializationProvider`. Source-generated serialization requires the aggregate type to be included in the serializer context when trimming or Native AOT is used. Keep snapshot schemas versioned together with aggregate schema versions.

## Optimistic Concurrency Handling

```csharp
try
{
    await repository.SaveAggregateAsync(order, cancellationToken);
}
catch (EventStreamConcurrencyException exception)
{
    logger.LogWarning(
        "Conflict for {AggregateType} {AggregateId}. Expected {ExpectedVersion}, actual {ActualVersion}.",
        exception.AggregateType,
        exception.AggregateId,
        exception.ExpectedVersion,
        exception.ActualVersion
    );
}
```

Concurrency conflicts are normal application outcomes. Reload the aggregate, re-evaluate the command against current state, and retry with a bounded policy. Do not silently overwrite a stream.

## Provider Query Patterns

Supported history patterns:

- Load the full stream for an aggregate identifier from version `0`.
- Load a tail from a snapshot version or explicit `fromVersion`.
- Inspect stored event metadata for audit and integration diagnostics.
- Build read models from application-owned projections.

Entity Framework Core queries the `carcass_events` table by the `(AggregateType, AggregateId, Version)` primary key and orders by `Version`. MongoDB queries `carcass_events` by aggregate type and aggregate identifier, orders by `Version`, and uses the unique stream version index. Run `MongoDbEventStore.EnsureIndexesAsync` during deployment before production history reads.

The event store contract does not provide global event ordering, subscription cursors, or cross-stream queries. Applications that need those capabilities design a read model or use a separate integration mechanism.

## Event Sourcing Anti-Patterns

- **Mutable events:** event records changed after persistence.
- **Unstable event names:** renaming storage names without upcasters or migration.
- **Business logic in `When`:** validation, side effects, or external calls during replay.
- **Snapshot as source of truth:** assuming snapshots are complete or immutable without version validation.
- **Skipping concurrency checks:** appending without expected version.
- **Publishing inside aggregate methods:** side effects during replay.
- **Missing upgrader tests:** shipping schema changes without old event fixtures.
- **Reflection lookup by type name:** replay must use explicit registrations.

## Acceptance Checklist

- Every event has a stable name, version, serializer, and deserializer.
- Replay works when the CLR event type is renamed but the storage name stays stable.
- Historical events upgrade through every registered step.
- Snapshot plus tail replay matches full stream replay.
- Concurrent writes produce `EventStreamConcurrencyException` with expected and actual versions.
- Event metadata round-trips through the selected provider.
- Event append and outbox enqueue commit or roll back together.
- Replay code contains no `Type.GetType` or assembly-qualified lookup.

