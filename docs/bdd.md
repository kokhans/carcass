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

