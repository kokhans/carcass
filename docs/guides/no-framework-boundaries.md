# No-Framework Boundaries

Carcass provides infrastructure building blocks. It does not provide an application framework, a runtime container, a mediator, a BDD runner, a projection daemon, or a stream identifier engine. Applications compose the building blocks with native .NET dependency injection and explicit code.

## BDD Runner

Carcass does not publish a BDD runner or a test framework package. Teams use xUnit or another .NET test framework with Shouldly assertions and `Given..._When..._Then...` names. Teams that need Gherkin feature files layer Reqnroll or another Cucumber-compatible runner in their test project and call domain methods or application handlers from step bindings.

The application owns feature files, step bindings, test packages, and reporting. Carcass domain and data packages contain no test framework dependency.

## CQRS Dispatch

Carcass does not provide a command dispatcher, query dispatcher, mediator, or reflection-based handler lookup. Applications declare one handler class per use case and call `HandleAsync` directly from a minimal API endpoint or controller.

```csharp
app.MapPost(
    "/orders",
    async (PlaceOrderRequest request, PlaceOrderHandler handler, CancellationToken cancellationToken) =>
    {
        Guid orderId = await handler.HandleAsync(
            new PlaceOrderCommand(OrderId.New(), request.Amount, request.Currency, request.CustomerName),
            cancellationToken
        );
        return Results.Created($"/orders/{orderId}", new PlaceOrderResponse(orderId));
    }
);
```

Direct calls keep handler dependencies visible, make startup registration fast, and keep trimming and Native AOT publishing free from runtime handler discovery.

## Projection Hosting

Carcass does not host projection daemons or maintain a projection subscription registry. Applications own projection workers and checkpoint storage with standard .NET services.

```csharp
using Carcass.Data.Core.EventSourcing.Checkpoints.Abstracts;
using Carcass.Data.Core.EventSourcing.Checkpoints.Repositories.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public sealed class OrderProjectionWorker(IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            using IServiceScope scope = scopeFactory.CreateScope();
            IEventStore eventStore = scope.ServiceProvider.GetRequiredService<IEventStore>();
            ICheckpointRepository checkpoints = scope.ServiceProvider.GetRequiredService<ICheckpointRepository>();
            Guid orderId = await NextOrderIdAsync(scope.ServiceProvider, stoppingToken);
            string streamName = $"Order:{orderId:D}";
            ICheckpoint? checkpoint = await checkpoints.LoadCheckpointAsync(
                streamName,
                "orders-projection",
                stoppingToken
            );
            long fromVersion = checkpoint?.CommittedPosition + 1 ?? 0;
            IReadOnlyList<StoredEvent> events = await eventStore.LoadEventsAsync(
                "Order",
                orderId,
                fromVersion,
                stoppingToken
            );
            foreach (StoredEvent storedEvent in events)
                await ProjectAsync(storedEvent, stoppingToken);
            if (events.Count > 0)
                await checkpoints.SaveCheckpointAsync(
                    streamName,
                    "orders-projection",
                    events[^1].Version,
                    stoppingToken
                );
        }
    }
}
```

The application chooses projection granularity, checkpoints, polling intervals, ordering, retries, idempotency, and rebuild procedures. `ICheckpointRepository` and provider implementations store checkpoint positions; they do not schedule work.

## Event Store Limits

Carcass event stores provide append and load by aggregate type, aggregate identifier, and stream version. They do not provide global event ordering, subscriptions, change feeds, generic stream identifiers, or a broker.

- The stream key is the aggregate type name and aggregate `Guid`, as documented by `Aggregate` and `IEventStore`.
- Optimistic concurrency applies per aggregate stream through `expectedVersion`.
- History reads return events for one stream in version order and support a minimum version for snapshot tail replay.
- Projections and integrations use the transactional outbox and provider-specific application queries rather than a Carcass subscription engine.
- Applications that need global streams or a broker own that design and its ordering guarantees outside Carcass event stores.
- MongoDB transactions and indexes are deployment responsibilities beyond the Carcass core contract.

## Application Modules

Carcass does not provide module kernels, plugin loaders, assembly scanning, or per-tenant containers. Applications compose packages with native `Microsoft.Extensions.DependencyInjection` registration methods, call `AddCarcass...` extensions from one composition root, and use constructor injection.

```csharp
services.AddCarcassHttp();
services.AddCarcassOpenApi();
services.AddCarcassLoggerAdapterFactory();
// Register application DbContexts, provider stores, handlers, and validation.
```

Modules remain ordinary application projects or libraries. Carcass packages do not discover or load them at runtime.

## Persistence, Validation, and UI

- Applications own EF Core migrations, MongoDB index deployment, connection strings, tenant data options, and schema changes.
- `Carcass.Http` validates requests through .NET 11 validation services and DataAnnotations; applications may use another validation library in their own code.
- `Carcass.OpenApi` generates documents and a document index UI. It does not bundle an interactive API explorer.
- `Carcass.Metadata` and `Carcass.SignalR` do not provide durable metadata storage, connection backplanes, or hosted outbox bridges.

## Decision Guide

When an application needs a capability that Carcass does not provide, choose the application-owned alternative before adding a new infrastructure abstraction.

| Need                     | Application-owned option                        | Why Carcass does not own it                                     |
| ------------------------ | ----------------------------------------------- | --------------------------------------------------------------- |
| BDD runner               | xUnit, Shouldly, optional Reqnroll              | Test tooling is a team choice and not infrastructure            |
| Command dispatch         | Explicit handler injected into endpoint         | Direct calls are visible, fast, and trimming friendly           |
| Query dispatch           | Explicit handler or provider query              | Query shapes and read models are application-specific           |
| Projection lifecycle     | `BackgroundService` with a scope per cycle      | Polling, recovery, and rebuild policy are domain-specific       |
| Stream identifier engine | `Guid` aggregate identifier plus domain wrapper | Provider-neutral global stream semantics do not fit every store |
| Event broker             | Outbox plus application transport adapter       | Broker choice and delivery guarantees are operational decisions |
| Application modules      | Ordinary projects and DI composition root       | Module loading creates hidden coupling and reflection           |
| Durable metadata         | Application `IMetadataStore` implementation     | Storage schema and consistency requirements vary                |
| SignalR backplane        | ASP.NET Core SignalR backplane provider         | Scale-out transport belongs to infrastructure deployment        |

## CQRS Without a Dispatcher

Direct handler invocation is the default. The sample application calls `PlaceOrderHandler` directly from a minimal API endpoint:

```csharp
app.MapPost(
    "/orders",
    async (
        PlaceOrderRequest request,
        HttpContext httpContext,
        PlaceOrderHandler handler,
        CancellationToken cancellationToken
    ) =>
    {
        IResult? failure = await request.ValidateAsync(httpContext, cancellationToken);
        if (failure is not null)
            return failure;

        Guid orderId = await handler.HandleAsync(
            new PlaceOrderCommand(OrderId.New(), request.Amount, request.Currency, request.CustomerName),
            cancellationToken
        );
        return Results.Created($"/orders/{orderId}", new PlaceOrderResponse(orderId));
    }
);
```

Do not add a dispatcher when the application has a small number of handlers. If an application later needs middleware-like behavior, compose handler decorators explicitly or use standard DI decorators, keeping registration and call sites visible.

## When to Add a New Carcass Package

Add a new package only when:

- The capability is reusable infrastructure across applications.
- It has a provider-neutral contract with at least one concrete implementation.
- It does not require an application shell, dispatcher, or hidden reflection.
- It can be tested without an external service or with an existing provider test harness.
- It does not duplicate a native .NET or Microsoft.Extensions API.
- It preserves the dependency direction enforced by `DependencyGuardTests`.

Do not add a package for one application's workflow, projection, handler registration convention, or hosting policy. Keep those in the application repository.

