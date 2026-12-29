# Testing

Carcass tests use xUnit, Shouldly, and NSubstitute. Tests are deterministic, offline, and named with `Given..._When..._Then...` patterns. Provider integration tests use SQLite in-memory connections for EF Core and in-memory fakes for MongoDB.

## Test Layers

| Layer         | Focus                                                  | Test style                                          |
| ------------- | ------------------------------------------------------ | --------------------------------------------------- |
| Domain        | Invariants, state transitions, equality, events        | Pure unit tests                                     |
| Application   | Command and query handlers, validation, transactions   | Unit tests with fakes or provider integration tests |
| Serialization | Event registry, source generation, upgraders           | Unit tests                                          |
| Providers     | Event streams, snapshots, outbox, inbox, isolation     | Integration tests with SQLite or Mongo fakes        |
| HTTP          | Validation, ProblemDetails, Result mapping, middleware | Request services tests or test host                 |
| OpenAPI       | Document generation, schemas, failure responses        | Test server and document assertions                 |
| Multitenancy  | Resolution strategies, scopes, options                 | Unit tests and middleware tests                     |
| SignalR       | Targeting, envelopes, validation, outbox               | Unit tests with recording publisher                 |
| Samples       | End-to-end order flow                                  | SQLite integration tests                            |

## Domain Tests

Keep domain tests fast and free of infrastructure.

```csharp
[Fact]
public void GivenPlacedOrder_WhenCompleted_ThenShouldChangeStatus()
{
    Order order = new() {Id = OrderId.New().Value};
    order.Place(OrderAmount.Create(15m, "eur"), "Grace Hopper");
    order.ClearDomainEvents();

    order.Complete();

    order.Status.ShouldBe("Completed");
    order.DomainEvents.ShouldContain(@event => @event is OrderCompleted);
}
```

Test both the successful path and the failure path:

```csharp
[Fact]
public void GivenCompletedOrder_WhenCompletedAgain_ThenShouldThrowDomainException()
{
    Order order = new() {Id = OrderId.New().Value};
    order.Place(OrderAmount.Create(15m, "eur"), "Grace Hopper");
    order.Complete();

    DomainException exception = Should.Throw<DomainException>(order.Complete);

    exception.Code.ShouldBe("orders.invalid-state");
    exception.Kind.ShouldBe(DomainFailureKind.Conflict);
}
```

## Application Tests

Use explicit handler tests for command and query flows. For transactions and outbox atomicity, use the provider integration pattern rather than mocking every internal store.

```csharp
using Carcass.Sample.Orders.DependencyInjection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

await using SqliteConnection connection = new("Data Source=:memory:");
await connection.OpenAsync();

ServiceCollection services = new();
// AddOrdersSample is the sample application's composition extension.
services.AddOrdersSample(options => options.UseSqlite(connection));
using ServiceProvider provider = services.BuildServiceProvider();

using (IServiceScope scope = provider.CreateScope())
{
    OrdersDbContext dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

using (IServiceScope scope = provider.CreateScope())
{
    PlaceOrderHandler handler = scope.ServiceProvider.GetRequiredService<PlaceOrderHandler>();
    Guid orderId = await handler.HandleAsync(
        new PlaceOrderCommand(OrderId.New(), 42.5m, "usd", "Ada Lovelace")
    );
}
```

The SQLite connection stays open for the test lifetime. The EF Core InMemory provider is not referenced because it does not exercise relational behavior.

## Provider Tests

Provider tests cover:

- Event append and load across versions.
- Optimistic concurrency conflicts and metadata.
- Snapshot plus tail replay and snapshot validation.
- Atomic event append and outbox enqueue.
- Outbox retry and inbox duplicate handling.
- Tenant isolation and soft delete behavior.
- Query shapes and index-related behavior.

MongoDB tests use in-memory fakes for the session and collection boundaries so tests remain offline. The fake session mutates backing lists so create, update, delete, and query behavior matches the session contract.

## HTTP Tests

Test validation and problem mapping with a request scope containing `AddOptions` and `AddLogging` when a result executes JSON serialization.

```csharp
IResult? failure = await request.ValidateAsync(httpContext, cancellationToken);

failure.ShouldNotBeNull();
```

Assertions cover:

- Synchronous and asynchronous validation results.
- Cancellation propagation.
- Multiple validation errors.
- Problem status, content type, `errors`, `code`, `traceId`, and `correlationId`.

## OpenAPI Tests

Use a test host to request `/openapi/v1.json` and assert:

- Document version and title.
- Operation paths and metadata.
- Failure response components and examples.
- Schema conventions for `Result<T>`, `ProblemDetails`, pagination, identifiers, enums, and unions.
- Multi-document routes and UI index.

## Multitenancy Tests

Test:

- Each resolution strategy independently.
- Strategy ordering and conflicting sources.
- Missing and inactive tenants.
- Nested and concurrent tenant scopes.
- Tenant-specific options binding and validation.
- HTTP middleware response status and problem shape.

## SignalR Tests

Test:

- Target scoping and tenant group formatting.
- Envelope validation.
- Safe error mapping.
- Connection tenant ownership.
- Outbox command serialization and dispatch.
- Metrics snapshots.
- `RecordingHubPublisher<THub>` publications.

## Test Data and Determinism

- Use fixed `TimeProvider` implementations for timestamp assertions.
- Use deterministic identifiers or generated identifiers with assertions on structure.
- Keep external services out of tests.
- Do not use `Thread.Sleep`; use deterministic waits or direct invocation.
- Clean static state such as `ServiceProviderLocator.Reset()` in test cleanup.
- Do not weaken assertions to mask concurrency or ordering flaws.

## Repository Commands

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet format style Carcass.slnx --verify-no-changes --no-restore
dotnet build Carcass.slnx -c Release --no-restore
dotnet test Carcass.slnx -c Release --no-build
```

