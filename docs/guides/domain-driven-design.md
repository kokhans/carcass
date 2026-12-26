# Domain-Driven Design

Carcass treats domain-driven design as an application modeling practice, not a framework. `Carcass.Data.Core` provides optional primitives that make DDD concepts explicit while allowing plain classes and records to remain valid domain models.

## Building Blocks

| Concept                 | Carcass type         | Purpose                                                       |
| ----------------------- | -------------------- | ------------------------------------------------------------- |
| Identity                | `Entity<TId>`        | Identity-based equality for domain entities                   |
| Aggregate root          | `AggregateRoot<TId>` | Records uncommitted domain events for a state-based aggregate |
| Event-sourced aggregate | `Aggregate`          | Replays domain events and tracks aggregate stream version     |
| Value object            | `ValueObject`        | Structural equality over immutable value components           |
| Domain event            | `IDomainEvent`       | Shared marker for state-based and event-sourced events        |
| Specification           | `Specification<T>`   | Reusable filtering, includes, ordering, and pagination        |

No base class is mandatory. A record can be a domain event without inheriting from a Carcass type, and a domain object can use `AggregateRoot<TId>` or remain a plain class when persistence is handled differently.

## Entities

`Entity<TId>` compares entities by concrete type and identifier. Transient entities without an identifier use reference equality.

```csharp
using Carcass.Data.Core.Domain.Entities;

public sealed class Customer : Entity<Guid>
{
    public Customer(Guid id, string name) : base(id)
    {
        Name = name;
    }

    public string Name { get; private set; }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Customer name is required.", nameof(name));

        Name = name.Trim();
    }
}
```

Equality example:

```csharp
Guid customerId = Guid.NewGuid();
Customer first = new(customerId, "Ada");
Customer second = new(customerId, "Grace");

first.ShouldBe(second);
first.GetHashCode().ShouldBe(second.GetHashCode());
```

## Value Objects

A value object has no identity and is defined by its components. `ValueObject` provides structural equality and hash codes.

```csharp
using Carcass.Core.Exceptions;
using Carcass.Data.Core.Domain.ValueObjects;

public sealed class Money : ValueObject
{
    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public string Currency { get; }

    public static Money Create(decimal amount, string currency)
    {
        if (amount < 0)
            throw new DomainException(
                "Amount cannot be negative.",
                "money.negative-amount",
                DomainFailureKind.Validation
            );
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            throw new DomainException(
                "Currency must contain three letters.",
                "money.invalid-currency",
                DomainFailureKind.Validation
            );

        return new Money(amount, currency.ToUpperInvariant());
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}
```

Keep value objects immutable. Validate constructor invariants and expose behavior methods instead of public setters.

## Aggregates

An aggregate protects one consistency boundary. All changes inside the aggregate pass through its methods, and external code changes the aggregate only through those methods.

### State-Based Aggregate

Use `AggregateRoot<TId>` when persistence is handled by application code or a mapper.

```csharp
using Carcass.Data.Core.Domain.Aggregates;
using Carcass.Data.Core.Domain.DomainEvents;

public sealed record OrderSubmitted(Guid OrderId, Money Total) : IDomainEvent;

public sealed class Order : AggregateRoot<Guid>
{
    private Order(Guid id, Money total) : base(id)
    {
        Total = total;
    }

    public Money Total { get; private set; }

    public bool IsSubmitted { get; private set; }

    public static Order Create(Guid id, Money total)
    {
        Order order = new(id, total);
        order.RaiseDomainEvent(new OrderSubmitted(id, total));
        return order;
    }

    public void Submit()
    {
        if (IsSubmitted)
            throw new InvalidOperationException("Order is already submitted.");

        IsSubmitted = true;
        RaiseDomainEvent(new OrderSubmitted(Id, Total));
    }
}
```

Clear uncommitted domain events with `ClearDomainEvents()` after persistence or dispatch.

### Event-Sourced Aggregate

Use `Aggregate` when the event stream is the source of truth.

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

`Apply` updates state, increments `Version`, and records the event in `DomainEvents`. `Load` replays history without adding events to `DomainEvents`.

## Domain Events

Domain events describe facts that already happened. Name events in the past tense and keep them immutable records.

```csharp
public sealed record OrderCompleted(Guid OrderId, DateTime CompletedAt) : IDomainEvent;
```

The event contract is shared by:

- `AggregateRoot<TId>.DomainEvents` for state-based aggregates.
- `Aggregate.Apply` and `Aggregate.Load` for event-sourced aggregates.
- `DomainEventTypeRegistry` and `EventSourcedAggregateRepository` for persistence.
- Outbox messages and integration handlers where the application chooses to publish the fact.

## Invariants and Failure Handling

- Throw `DomainException` for predictable business rule failures.
- Use `DomainFailureKind.Validation`, `RuleViolation`, `NotFound`, `Conflict`, or `Forbidden` to map failures to stable HTTP responses.
- Return normal values for successful operations.
- Reserve `Result<T>` for expected recoverable outcomes where callers branch on failure details.
- Do not expose mutable collections or public setters that allow callers to bypass invariants.

```csharp
public void Complete()
{
    if (Status != "Placed")
        throw new DomainException(
            "Only a placed order can be completed.",
            "orders.invalid-state",
            DomainFailureKind.Conflict
        );

    Apply(new OrderCompleted(Id, DateTime.UtcNow));
}
```

## Aggregate Boundary Checklist

- Does the aggregate protect every invariant that must change atomically?
- Are all state changes expressed through aggregate methods?
- Are domain events immutable facts with stable names?
- Does the aggregate avoid direct persistence or HTTP dependencies?
- Does the application handler load one aggregate, invoke one behavior, and persist the result?
- Are cross-aggregate processes coordinated through outbox messages or explicit application orchestration?

## Strongly Typed Identifiers

Event-sourced storage uses a `Guid` aggregate identifier. Domain code can wrap the value in a strongly typed identifier.

```csharp
public readonly record struct OrderId(Guid Value)
{
    public static OrderId New() => new(Guid.NewGuid());
}
```

Keep the wrapper at the domain boundary and convert to `Guid` when calling `IAggregateRepository`.

## Specifications

`Specification<T>` builds query filters for provider queries.

```csharp
using Carcass.Data.Core.Specifications;

Specification<Order> specification = new Specification<Order>()
    .Where(order => order.Status == "Placed")
    .OrderByDesc(order => order.PlacementDate)
    .Page(0, 20);

IQueryable<Order> query = dbContext.Orders
    .AsQueryable()
    .ApplySpecification(specification);
```

Specifications are query helpers. They do not replace aggregate methods or enforce domain invariants.

