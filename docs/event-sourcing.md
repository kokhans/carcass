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
using Carcass.Core.Abstracts;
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

`DomainEventUpgraderDispatcher` resolves upgraders from the current scope and applies multi-step chains. It rejects cycles, chains longer than 64 steps, null results, and failing upgraders with contextual errors. Upgrading preserves the stored event identifier and metadata.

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

- Entity Framework Core stores events and outbox records in the same `DbContext`; `EntityFrameworkCoreSession` wraps the shared connection transaction. `ApplyCarcassDataModel` configures the event stream primary key `(AggregateType, AggregateId, Version)`, a unique `EventId` index, and outbox indexes for `IdempotencyKey` and `(ProcessedAt, NextAttemptAt)`. Standard aggregate history reads use the event stream key and require no full scan.
- MongoDB uses a client session transaction and requires a replica set or sharded cluster. `MongoDbEventStore.EnsureIndexesAsync` creates the unique `(AggregateType, AggregateId, Version)` index `ux_carcass_events_stream_version` and the unique `EventId` index `ux_carcass_events_event_id`. Call `EnsureIndexesAsync` during application startup or deployment before enabling event history traffic; the provider does not create indexes automatically.
- Standard history reads query by aggregate type, aggregate identifier, and minimum version ordered by version in both providers.
- MongoDB stores an additional tenant filter in event queries when a tenant accessor is active.

## AOT and Trimming

Event registration delegates accept `JsonSerializerContext` type information and avoid reflection during replay. The reflection-based `Register<TEvent>(eventName)` and `AddCarcassDomainEvent<TEvent>(eventName)` overloads are annotated `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]` because they use the generic `ISerializationProvider` methods. Use explicit delegates for trimmed or Native AOT applications.

The `samples/Carcass.AotSmoke` project publishes with Native AOT and exercises event registration, source-generated serialization, dependency injection, and a minimal API endpoint. The `samples/Carcass.Sample.Orders` project demonstrates durable event storage, outbox enqueue, replay, and completion with SQLite.

