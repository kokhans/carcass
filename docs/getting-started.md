# Getting Started

## Prerequisites

- .NET 11 SDK
- A code editor such as Visual Studio, JetBrains Rider, or Visual Studio Code
- A terminal in the repository root

## Install Packages

Add only the modules an application needs:

```bash
dotnet add package Carcass.Core
dotnet add package Carcass.Http
dotnet add package Carcass.OpenApi
dotnet add package Carcass.Logging
dotnet add package Carcass.Metadata
dotnet add package Carcass.Multitenancy.Core
dotnet add package Carcass.Multitenancy.AspNetCore
dotnet add package Carcass.Data.Core
dotnet add package Carcass.Data.EntityFrameworkCore
dotnet add package Carcass.Data.MongoDb
dotnet add package Carcass.SignalR
```

Use [Package Selection](guides/package-selection.md) to choose the smallest set for an application shape. Do not install both data providers unless the application supports two persistence backends.

## Minimal HTTP Application

```csharp
using System.Text.Json;
using Carcass.Core.Abstracts;
using Carcass.Core.Json.Providers;
using Carcass.Http.Validation;
using Carcass.OpenApi.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddCarcassLoggerAdapterFactory();
builder.Services.AddCarcassHttp();
builder.Services.AddCarcassOpenApi(options =>
{
    options.Title = "Orders API";
    options.Version = "1.0";
});
builder.Services.AddSingleton<ISerializationProvider>(_ =>
    new SystemTextJsonProvider(new JsonSerializerOptions())
);

WebApplication app = builder.Build();

app.UseCarcassHttp();
app.MapCarcassHealthChecks();
app.UseCarcassOpenApi();
app.UseCarcassOpenApiUi();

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

app.Run();
```

Order of middleware matters. Apply tenant resolution before `UseCarcassHttp` when logging, telemetry, or data access needs the resolved tenant:

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Carcass.Multitenancy.AspNetCore.ResolutionStrategies;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.Stores;

builder.Services
    .AddCarcassMultitenancyAspNetCore<MyTenant>()
    .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
    .WithTenantStore<InMemoryTenantStore<MyTenant>>()
    .WithTenantResolutionOptions(new TenantResolutionOptions
    {
        RequireTenant = true,
        RejectConflictingTenants = true
    });

// Place app.UseAuthentication() before tenant middleware when claims resolve tenants.
app.UseCarcassMultitenancy<MyTenant>();
app.UseCarcassHttp();
```

## Event-Sourcing Registration

```csharp
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Snapshotting;
using Carcass.Sample.Orders.Domain;

builder.Services.AddCarcassEventSourcingDomainEvents();
builder.Services.AddCarcassDomainEvent<OrderPlaced>(
    OrderEventNames.OrderPlaced,
    1,
    serializer: static (_, domainEvent) =>
        JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
    deserializer: static (_, payload) =>
        JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
);
builder.Services.AddCarcassEventSourcingOptions(new EventSourcingOptions
{
    SnapshotPolicy = SnapshotPolicy.Every(50)
});
builder.Services.AddCarcassEventSourcedAggregateRepository();
```

Use explicit serializer delegates for trimming and Native AOT. The reflection-based convenience overloads are available for general applications and are annotated with trimming and AOT analysis attributes.

## Data Provider Registration

Entity Framework Core:

```csharp
using Carcass.Data.EntityFrameworkCore.Extensions;

builder.Services.AddDbContext<OrdersDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddCarcassEntityFrameworkCoreSession<OrdersDbContext>();
builder.Services.AddCarcassEntityFrameworkCoreEventStore<OrdersDbContext>();
builder.Services.AddCarcassEntityFrameworkCoreSnapshotRepository<OrdersDbContext>();
builder.Services.AddCarcassEntityFrameworkCoreOutboxStore<OrdersDbContext>();
builder.Services.AddCarcassEntityFrameworkCoreInboxStore<OrdersDbContext>();
```

MongoDB:

```csharp
using Carcass.Data.MongoDb.Options;

builder.Services.AddCarcassMongoDb(builder.Configuration);
builder.Services.AddCarcassMongoDbSession();
builder.Services.AddCarcassMongoDbEventStore();
builder.Services.AddCarcassMongoDbSnapshotRepository();
builder.Services.AddCarcassMongoDbOutboxStore();
builder.Services.AddCarcassMongoDbInboxStore();
```

For MongoDB, call `MongoDbEventStore.EnsureIndexesAsync` during startup or deployment before relying on event history queries.

## Run the Samples

```bash
dotnet run --project samples/Carcass.Sample.Orders --urls http://127.0.0.1:5080
dotnet test tests/Carcass.Sample.Orders.UnitTests/Carcass.Sample.Orders.UnitTests.csproj
```

See [Samples](projects/samples.md) for request examples and the complete flow.

## Build, Test, Benchmark, and Publish AOT

Run the full verification used by CI:

```bash
dotnet restore Carcass.slnx --locked-mode
dotnet format style Carcass.slnx --verify-no-changes --no-restore
dotnet build Carcass.slnx -c Release --no-restore
dotnet test Carcass.slnx -c Release --no-build
```

Run the benchmark console and Native AOT smoke sample from the repository root:

```bash
dotnet run --project benchmarks/Carcass.Benchmarks -c Release
dotnet publish samples/Carcass.AotSmoke/Carcass.AotSmoke.csproj \
  -c Release \
  -r osx-arm64 \
  --self-contained true \
  -o /tmp/carcass-aot
/tmp/carcass-aot/Carcass.AotSmoke
```

## Local NuGet Packaging

Pack and publish packages to a local feed:

```bash
pwsh ./scripts/NuGetPackAndPublish.ps1 -Version 3.0.0
```

Pass `-Source <path-or-url>` to target a different local feed or remote NuGet source, and `-ApiKey <key>` when pushing to a remote source.

## Documentation Map

- [Documentation Index](README.md)
- [Architecture](architecture.md)
- [Packages and Dependency Injection](packages.md)
- [Domain-Driven Design](guides/domain-driven-design.md)
- [Behavior-Driven Development](guides/bdd.md)
- [CQRS and Explicit Handlers](guides/cqrs.md)
- [Event Sourcing](guides/event-sourcing.md)
- [Sessions, Transactions, Outbox, and Inbox](guides/sessions-outbox-inbox.md)
- [HTTP API Contracts](guides/http-api-contracts.md)
- [OpenAPI](guides/openapi.md)
- [Observability](guides/observability.md)
- [Testing](guides/testing.md)
- [AOT and Trimming](guides/aot-trimming.md)
- [Performance](guides/performance.md)
- [Security](guides/security.md)
