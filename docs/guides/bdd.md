# Behavior-Driven Development Practice

Carcass supports behavior-driven development with ordinary xUnit tests and Shouldly assertions. Carcass does not publish a BDD runner, a test framework, or a Cucumber integration package.

## Naming and Structure

Use `Given..._When..._Then...` method names for domain and integration tests. The name states the initial context, the action, and the observable outcome.

```csharp
using Carcass.Sample.Orders.Domain;
using Shouldly;
using Xunit;

public sealed class OrderBehaviorTests
{
    [Fact]
    public void GivenNewOrder_WhenPlaced_ThenShouldRecordPlacedEventAndState()
    {
        Order order = new() {Id = OrderId.New().Value};
        OrderAmount amount = OrderAmount.Create(42.5m, "usd");

        order.Place(amount, "Ada Lovelace");

        order.Status.ShouldBe("Placed");
        order.Amount.ShouldBe(42.5m);
        order.Currency.ShouldBe("USD");
        order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderPlaced>();
    }
}
```

## Event-Sourcing Scenario

Event-sourcing behavior tests replay persisted domain events into an aggregate and assert the resulting state without opening a database connection.

```csharp
using Carcass.Sample.Orders.Domain;
using Shouldly;
using Xunit;

public sealed class OrderReplayTests
{
    [Fact]
    public void GivenPlacedOrderEvents_WhenOrderIsReplayed_ThenShouldRestoreState()
    {
        Guid orderId = Guid.NewGuid();
        Order order = new() {Id = orderId};

        order.Load(
            1,
            [
                new OrderPlaced(orderId, 42.5m, "USD", "Ada Lovelace"),
                new OrderCompleted(orderId)
            ]
        );

        order.Status.ShouldBe("Completed");
        order.Amount.ShouldBe(42.5m);
        order.Currency.ShouldBe("USD");
        order.CustomerName.ShouldBe("Ada Lovelace");
        order.Version.ShouldBe(1);
        order.DomainEvents.ShouldBeEmpty();
    }
}
```

Provider integration tests extend the same story with `EventSourcedAggregateRepository`, `IEventStore`, and an InMemory or SQLite test host. The sample persistence test verifies that placing an order writes both the event stream and the outbox message in one transaction.

## Optional Cucumber-Compatible Tools

Teams that want Gherkin feature files can layer Reqnroll, SpecFlow-compatible tools, or another Cucumber-compatible runner outside Carcass. Keep the runner in the test project and call application handlers or domain methods from step bindings.

```gherkin
Feature: Place Order
  Scenario: Place a valid order
    Given a new order
    When the customer places an order for 42.50 USD
    Then the order status is Placed
    And an OrderPlaced event is recorded
```

```csharp
using Reqnroll;
using Shouldly;

[Binding]
public sealed class PlaceOrderSteps
{
    private readonly Order _order = new() {Id = Guid.NewGuid()};

    [When("the customer places an order for 42.50 USD")]
    public void WhenTheCustomerPlacesAnOrder()
    {
        _order.Place(OrderAmount.Create(42.5m, "USD"), "Ada Lovelace");
    }

    [Then("the order status is Placed")]
    public void ThenTheOrderStatusIsPlaced()
    {
        _order.Status.ShouldBe("Placed");
    }
}
```

Carcass keeps domains, aggregates, event stores, and repositories independent of the chosen BDD runner. The test project owns the runner package, feature files, and step bindings.

## Three Practices

BDD works through three connected activities:

1. **Discovery:** Example conversations identify concrete scenarios, rules, and edge cases.
2. **Formulation:** Scenarios become shared descriptions using business language.
3. **Automation:** Scenarios become executable tests that assert observable behavior.

Carcass does not prescribe a discovery workshop format or a scenario storage format. The repository uses Given/When/Then test names for unit, integration, and acceptance tests.

## Process Flow

```mermaid
flowchart LR
    A[Business example] --> B[Given context]
    B --> C[When action]
    C --> D[Then outcome]
    D --> E[xUnit and Shouldly test]
    E --> F[Application handler]
    F --> G[Domain aggregate]
    G --> H[Event or state assertion]
```

Keep each scenario focused on one behavior. A scenario that needs many actions usually describes several behaviors and should be split.

## Domain Scenario with State-Based Aggregate

```csharp
using Carcass.Data.Core.Domain.Aggregates;
using Carcass.Data.Core.Domain.DomainEvents;
using Shouldly;
using Xunit;

public sealed record DiscountApplied(decimal Amount) : IDomainEvent;

public sealed class Invoice : AggregateRoot<Guid>
{
    public Invoice(Guid id, decimal total) : base(id)
    {
        Total = total;
    }

    public decimal Total { get; private set; }

    public void ApplyDiscount(decimal amount)
    {
        if (amount <= 0 || amount > Total)
            throw new ArgumentOutOfRangeException(nameof(amount));

        Total -= amount;
        RaiseDomainEvent(new DiscountApplied(amount));
    }
}

public sealed class InvoiceBehaviorTests
{
    [Fact]
    public void GivenInvoiceWithTotal_WhenDiscountApplied_ThenShouldReduceTotalAndRaiseEvent()
    {
        Invoice invoice = new(Guid.NewGuid(), 100m);
        invoice.ClearDomainEvents();

        invoice.ApplyDiscount(15m);

        invoice.Total.ShouldBe(85m);
        invoice.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<DiscountApplied>().Amount.ShouldBe(15m);
    }
}
```

## Event-Sourcing Scenario with Repository

Application-level event-sourcing tests load an aggregate from an event stream and assert that replay produces the same state as the in-memory behavior test.

```csharp
using System.Text.Json;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Shouldly;
using Xunit;

public sealed class OrderEventSourcingTests
{
    [Fact]
    public async Task GivenStoredOrderEvents_WhenAggregateIsLoaded_ThenShouldReplayState()
    {
        TestEventStore store = new(); // Application test fake implementing IEventStore.
        DomainEventTypeRegistry registry = new();
        registry.Register<OrderPlaced>(
            "orders.order-placed",
            1,
            serializer: static (_, domainEvent) =>
                JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
            deserializer: static (_, payload) =>
                JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
        );
        EventSourcedAggregateRepository repository = new(
            store,
            new SystemTextJsonProvider(new JsonSerializerOptions()),
            registry
        );

        Guid orderId = Guid.NewGuid();
        Order order = new() {Id = orderId};
        order.Place(OrderAmount.Create(20m, "usd"), "Ada Lovelace");
        await repository.SaveAggregateAsync(order);

        Order loaded = await repository.LoadAggregateAsync<Order>(orderId);

        loaded.Status.ShouldBe("Placed");
        loaded.Amount.ShouldBe(20m);
        loaded.Currency.ShouldBe("USD");
        loaded.DomainEvents.ShouldBeEmpty();
    }
}
```

Provider tests repeat the same scenario with SQLite or MongoDB test doubles. The behavior and assertions stay the same while infrastructure changes.

## Handler Scenario

Test an explicit handler with the same Given/When/Then structure.

```csharp
[Fact]
public async Task GivenValidPlaceOrderCommand_WhenHandled_ThenShouldPersistOrderAndOutbox()
{
    await using SqliteConnection connection = new("Data Source=:memory:");
    await connection.OpenAsync();

    using ServiceProvider provider = BuildOrdersProvider(connection);
    Guid orderId;
    using (IServiceScope scope = provider.CreateScope())
    {
        PlaceOrderHandler handler = scope.ServiceProvider.GetRequiredService<PlaceOrderHandler>();
        orderId = await handler.HandleAsync(
            new PlaceOrderCommand(OrderId.New(), 42.5m, "usd", "Ada Lovelace")
        );
    }

    using (IServiceScope scope = provider.CreateScope())
    {
        IEventStore eventStore = scope.ServiceProvider.GetRequiredService<IEventStore>();
        (await eventStore.LoadEventsAsync(nameof(Order), orderId)).Count.ShouldBe(1);
    }
}
```

## Optional Reqnroll Layering

When a team uses Gherkin feature files, keep the runner in the test project and call application handlers or domain methods from step bindings.

```gherkin
Feature: Place Order
  Scenario: Place a valid order
    Given a new order
    When the customer places an order for 42.50 USD
    Then the order status is Placed
    And an OrderPlaced event is recorded
```

Recommended layering:

1. Feature files describe business examples.
2. Step definitions translate Gherkin sentences into application commands or direct domain calls.
3. Application handlers execute with real or fake providers.
4. xUnit assertions or Shouldly assertions verify observable outcomes.
5. The runner produces reports; Carcass remains independent of the runner package.

Do not put business rules in step definitions. Step bindings are translation code.

## Test Design Rules

- Name tests with `Given..._When..._Then...` when the test expresses behavior.
- Assert observable state and emitted events; avoid asserting internal private methods.
- Use fixed `TimeProvider` values for time-dependent behavior.
- Keep tests offline and deterministic.
- Cover both the happy path and the failure path.
- Use the domain method directly for domain rules and the handler for application flow.
- Use the provider integration test for transaction, metadata, and index behavior.
- Do not duplicate all assertions at every layer; choose the smallest layer that can prove the behavior.

## Anti-Patterns

- **Assertion-only BDD:** naming tests Given/When/Then without describing business behavior.
- **Step logic in Gherkin:** putting branching and domain rules in step definitions.
- **Shared mutable fixtures:** tenant or static service locator state leaking between tests.
- **Provider assertions in domain tests:** coupling domain behavior to database schema.
- **Scenario explosion:** one test covering many unrelated actions.
- **Mock-only transaction tests:** mocking a session and claiming atomicity without exercising a real provider transaction.

## Review Checklist

- Does the test name describe context, action, and outcome?
- Does the scenario prove one business rule?
- Are failure paths covered?
- Is the test deterministic and independent of execution order?
- Does the test use the smallest suitable layer?
- Does optional external tooling remain outside Carcass package dependencies?

