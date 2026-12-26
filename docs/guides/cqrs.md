# CQRS Boundaries and Explicit Handlers

Carcass does not provide a command dispatcher, query dispatcher, mediator, or reflection-based handler registry. Application code declares handlers explicitly and minimal API endpoints or controllers call them directly.

## Responsibilities

- Write handlers load or create aggregates, enforce domain rules, save events, and enqueue outbox messages inside one transaction.
- Read handlers load aggregates or query read models and return plain values.
- Endpoints validate request models, call one handler, and translate the handler outcome into an HTTP response.
- Aggregate methods throw `DomainException` for invariant violations. Handlers return `Result<T>` only when the caller must branch on an expected recoverable failure.
- Carcass does not provide projections, read-model tables, or a query bus. The application owns read models and projection workers.

## Command Flow

```csharp
using System.Text.Json;
using Carcass.Data.Core.EventSourcing.Aggregates.Repositories.Abstracts;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.Data.Core.Sessions.Extensions;
using Carcass.Data.EntityFrameworkCore.Sessions.Abstracts;
using Carcass.Sample.Orders.Contracts;
using Carcass.Sample.Orders.Domain;

public sealed class PlaceOrderHandler(
    IAggregateRepository aggregateRepository,
    IOutboxStore outboxStore,
    IEntityFrameworkCoreSession session
)
{
    public async Task<Guid> HandleAsync(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        OrderAmount amount = OrderAmount.Create(command.Amount, command.Currency);
        Order order = new() {Id = command.OrderId.Value};
        order.Place(amount, command.CustomerName);
        OrderPlaced placed = (OrderPlaced) order.DomainEvents.Single();
        string payload = JsonSerializer.Serialize(placed, OrdersJsonContext.Default.OrderPlaced);

        await session.ExecuteInTransactionAsync(
            async token =>
            {
                await aggregateRepository.SaveAggregateAsync(order, token);
                await outboxStore.AddAsync(
                    new OutboxMessage
                    {
                        Type = OrderEventNames.OrderPlaced,
                        Payload = payload,
                        IdempotencyKey = $"order-placed:{order.Id:D}"
                    },
                    token
                );
            },
            cancellationToken
        );

        return order.Id;
    }
}
```

## Query Flow

```csharp
using Carcass.Data.Core.EventSourcing.Aggregates.Repositories.Abstracts;
using Carcass.Sample.Orders.Contracts;
using Carcass.Sample.Orders.Domain;

public sealed class GetOrderHandler(IAggregateRepository aggregateRepository)
{
    public async Task<OrderView?> HandleAsync(Guid orderId, CancellationToken cancellationToken)
    {
        Order order = await aggregateRepository.LoadAggregateAsync<Order>(orderId, cancellationToken);
        if (order.Version < 0)
            return null;

        return new OrderView(order.Id, order.Amount, order.Currency, order.CustomerName, order.Status);
    }
}
```

## Minimal API Endpoint

```csharp
using Carcass.Http.Validation;
using Carcass.Sample.Orders.Application;
using Carcass.Sample.Orders.Contracts;
using Carcass.Sample.Orders.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

app.MapGet(
    "/orders/{orderId:guid}",
    async (Guid orderId, GetOrderHandler handler, CancellationToken cancellationToken) =>
    {
        OrderView? order = await handler.HandleAsync(orderId, cancellationToken);
        return order is null ? Results.NotFound() : Results.Ok(order);
    }
);

app.MapPost(
    "/orders",
    async (
        PlaceOrderRequest request,
        HttpContext httpContext,
        PlaceOrderHandler handler,
        CancellationToken cancellationToken
    ) =>
    {
        IResult? validationFailure = await request.ValidateAsync(httpContext, cancellationToken);
        if (validationFailure is not null)
            return validationFailure;

        Guid orderId = await handler.HandleAsync(
            new PlaceOrderCommand(OrderId.New(), request.Amount, request.Currency, request.CustomerName),
            cancellationToken
        );
        return Results.Created($"/orders/{orderId}", new PlaceOrderResponse(orderId));
    }
);
```

The endpoint calls `PlaceOrderHandler` directly. Dependencies are resolved by the ASP.NET Core request scope, and a failed validation returns `application/problem+json` without invoking the handler.

## Handler Design Rules

- One handler owns one use case and exposes one `HandleAsync` method.
- Handlers accept command or query records and explicit `CancellationToken` values.
- Handlers do not resolve services from `IServiceProvider` when constructor injection is available.
- Endpoints do not contain business rules, persistence code, or event registration.
- Domain exceptions propagate to `UseCarcassHttp`, which maps `DomainFailureKind` to stable status codes and problem details.
- Write handlers open one transactional session when an event append and an outbox enqueue must commit or roll back together.

## Write Path Process

```mermaid
sequenceDiagram
    participant Endpoint
    participant Validation as Validation helper
    participant Handler as Command handler
    participant Aggregate as Aggregate
    participant Session as Transactional session
    participant Repository as Aggregate repository
    participant Outbox as Outbox store

    Endpoint->>Validation: Validate request
    Validation-->>Endpoint: Problem or null
    Endpoint->>Handler: PlaceOrderCommand
    Handler->>Aggregate: Create and enforce invariants
    Handler->>Session: Begin transaction
    Handler->>Repository: Save aggregate
    Repository->>Repository: Serialize registered events
    Handler->>Outbox: Add integration message
    Session-->>Handler: Commit or rollback
    Handler-->>Endpoint: Order identifier
```

Command handlers should:

1. Validate command shape and construct domain value objects.
2. Load or create the aggregate.
3. Call one aggregate behavior method.
4. Capture a domain event or outbox payload when integration is required.
5. Open one transaction for the write scope.
6. Persist aggregate events and outbox messages together.
7. Return an identifier or plain result.

The sample `PlaceOrderHandler` implements this process in `samples/Carcass.Sample.Orders/Application/PlaceOrderHandler.cs`.

## Read Path Process

```mermaid
sequenceDiagram
    participant Endpoint
    participant Handler as Query handler
    participant Repository as Aggregate repository
    participant Store as Event store
    participant Projection as Read model

    Endpoint->>Handler: Query
    Handler->>Repository: Load aggregate
    Repository->>Store: Load events from snapshot/version
    Store-->>Repository: Stored events
    Repository-->>Handler: Replayed aggregate
    Handler->>Projection: Optional read-model query
    Handler-->>Endpoint: Response view
```

Query handlers should:

1. Accept a query record with explicit identifiers and filters.
2. Load the aggregate or read model through the narrowest dependency.
3. Return a plain response shape; return `null` only when the endpoint contract expects a not-found response.
4. Never mutate aggregates, open write transactions, or enqueue outbox messages.

## Transaction Ownership

Pick one owner for each transaction boundary:

- **Handler-owned:** the handler injects `IEntityFrameworkCoreSession` or `IMongoDbSession` and wraps aggregate and outbox operations in `ExecuteInTransactionAsync`.
- **Endpoint-owned:** the endpoint opens a transaction and calls an application service that performs all writes.
- **Provider-neutral handler:** depend on `IAggregateRepository` and `IOutboxStore` and let a composition-root service supply the transaction session.

Do not open nested transactions. Do not resolve a second `DbContext` or MongoDB session inside one transaction scope.

Example handler-owned transaction:

```csharp
await session.ExecuteInTransactionAsync(
    async token =>
    {
        await aggregateRepository.SaveAggregateAsync(order, token);
        await outboxStore.AddAsync(
            new OutboxMessage
            {
                Type = OrderEventNames.OrderPlaced,
                Payload = payload,
                IdempotencyKey = $"order-placed:{order.Id:D}"
            },
            token
        );
    },
    cancellationToken
);
```

## Validation Boundary

Validation happens in two places:

- Request validation: DataAnnotations and shape checks in the endpoint or API layer.
- Domain validation: invariants inside aggregate methods and value object factories.

Request validation returns HTTP 400 with validation errors. Domain validation throws `DomainException`, which the HTTP pipeline maps to 400, 404, 409, 422, or 403 based on `DomainFailureKind`.

Do not rely on request validation to protect domain invariants. A message handler, background job, or alternate API can call the same handler without the endpoint validator.

## Expected Failures and Result<T>

Use `Result<T>` only when a handler contract has a recoverable expected outcome that callers want to inspect without throwing.

```csharp
public async Task<Result<OrderView>> HandleAsync(GetOrderQuery query, CancellationToken cancellationToken)
{
    Order order = await repository.LoadAggregateAsync<Order>(query.OrderId, cancellationToken);
    if (order.Version < 0)
        return Result<OrderView>.Fail(failureReason: "Order was not found.");

    return Result<OrderView>.Success(new OrderView(order.Id, order.Status));
}
```

Do not wrap every command or query in `Result<T>`. Do not convert unexpected infrastructure exceptions into domain failures at the handler level. Let the HTTP middleware map unexpected exceptions to 500.

## Read Models and Projections

CQRS does not require event sourcing. A read handler can query a relational table, a MongoDB collection, or an in-memory model directly.

When using event sourcing:

- Keep write aggregates minimal and invariant-focused.
- Build read models through application-owned projection workers.
- Save projection positions with `ICheckpointRepository`.
- Make projections idempotent because a worker can retry after a crash.
- Use outbox messages for cross-boundary side effects instead of calling external systems inside aggregate methods.

Carcass does not provide a projection daemon. A worker creates a scope, reads events, updates the read model, saves the checkpoint, and applies its own retry and backoff policy.

## Testing a CQRS Flow

Test in three layers:

1. **Domain test:** aggregate behavior with no infrastructure.
2. **Handler test:** command or query with in-memory fakes or a provider scope.
3. **Endpoint test:** validation, status code, ProblemDetails shape, and response payload.

The sample persistence test proves one handler-owned transaction writes both the event stream and the outbox message and that outbox processing runs once.

## Anti-Patterns

- **Dispatcher in a library:** adding a command bus or handler registry when direct calls are visible and fast.
- **Anemic domain with logic in handlers:** placing invariants in handlers instead of aggregate methods.
- **Transaction per repository call:** opening one transaction for event append and another for outbox enqueue.
- **Query handlers with side effects:** mutating state during a query.
- **Universal Result<T>:** returning `Result<T>` for every method even when failure branches are not expected.
- **Projection inside aggregate:** querying read models or calling external services from `When`.
- **Broad handler dependencies:** injecting the entire service provider or unrelated stores.

