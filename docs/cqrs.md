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

