# Samples

Carcass includes two runnable samples:

- `samples/Carcass.Sample.Orders`: a minimal API with DDD primitives, event sourcing, explicit CQRS handlers, validation, transactional outbox, SQLite, and Given/When/Then tests.
- `samples/Carcass.AotSmoke`: a Native AOT and trimming smoke sample for event registration, source-generated serialization, dependency injection, and minimal API endpoints.

## Orders Sample

### Structure

```text
samples/Carcass.Sample.Orders/
  Application/
    CompleteOrderHandler.cs
    GetOrderHandler.cs
    OutboxWorker.cs
    PlaceOrderHandler.cs
    SampleOutboxHandler.cs
  Contracts/
    OrderContracts.cs
  Data/
    OrdersDbContext.cs
  DependencyInjection/
    OrdersSampleServiceCollectionExtensions.cs
  Domain/
    Order.cs
    OrderAmount.cs
    OrderEvents.cs
    OrderId.cs
  Program.cs
  README.md
```

### Domain Flow

1. `PlaceOrderRequest` validates amount, currency, and customer name.
2. `PlaceOrderHandler` creates an `Order`, places it, and records an `OrderPlaced` event.
3. The handler opens an EF Core session transaction.
4. `IAggregateRepository` saves the event through `EntityFrameworkCoreEventStore`.
5. `IOutboxStore` writes an outbox message in the same transaction.
6. `OutboxWorker` or `POST /outbox/process` processes pending messages.
7. `CompleteOrderHandler` loads the aggregate, calls `Complete`, and saves an `OrderCompleted` event.
8. `GetOrderHandler` loads and replays the aggregate and returns `OrderView`.

```mermaid
flowchart LR
    Request[POST /orders] --> Validation[ValidateAsync]
    Validation --> Place[PlaceOrderHandler]
    Place --> Order[Order.Place]
    Order --> Event[OrderPlaced]
    Place --> Tx[ExecuteInTransactionAsync]
    Tx --> Events[Event store]
    Tx --> Outbox[Outbox store]
    Outbox --> Worker[OutboxWorker]
    Worker --> Handler[SampleOutboxHandler]
```

### Run

```bash
dotnet run --project samples/Carcass.Sample.Orders --urls http://127.0.0.1:5080
```

The application creates `orders-sample.db` in the current working directory.

### Exercise

```bash
curl -X POST http://127.0.0.1:5080/orders \
  -H 'Content-Type: application/json' \
  -d '{"amount":42.50,"currency":"USD","customerName":"Ada Lovelace"}'

curl -X GET http://127.0.0.1:5080/orders/<order-id>

curl -X POST http://127.0.0.1:5080/orders/<order-id>/complete

curl -X POST http://127.0.0.1:5080/outbox/process
```

### Sample Tests

`tests/Carcass.Sample.Orders.UnitTests` contains:

- Domain behavior tests for place, complete, completion failure, and value equality.
- A SQLite persistence test that creates the schema, places an order, verifies event and outbox persistence, processes the outbox once, and queries the order view.

```bash
dotnet test tests/Carcass.Sample.Orders.UnitTests/Carcass.Sample.Orders.UnitTests.csproj
```

## AOT Smoke Sample

`samples/Carcass.AotSmoke` registers `SmokeEvent` with explicit source-generated delegates, registers Carcass HTTP and event-sourcing services, maps `/smoke`, starts the host on a loopback port, calls the endpoint, and prints `Carcass AOT smoke passed.`.

```bash
dotnet publish samples/Carcass.AotSmoke/Carcass.AotSmoke.csproj \
  -c Release \
  -r osx-arm64 \
  --self-contained true \
  -o /tmp/carcass-aot
/tmp/carcass-aot/Carcass.AotSmoke
```

The smoke sample avoids reflection-based serialization provider overloads. A clean publish must not report trimming analyzer errors.

## Sample Rules

- Samples remain offline and use no external services.
- Samples demonstrate application-owned handlers and architecture without adding framework abstractions to Carcass.
- Sample projects are not packed as NuGet packages.
- Sample configuration uses local development file paths and fake data only.
- Update sample README and tests whenever a sample changes behavior.

