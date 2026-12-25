# Carcass.SignalR

Typed SignalR hubs and publishers with message envelopes, tenant-scoped targeting, connection tracking, validation, safe error mapping, outbox dispatch, metrics, authentication refresh support, and a test publisher.

## Installation

```bash
dotnet add package Carcass.SignalR
```

## Quickstart

```csharp
using Carcass.SignalR.Hubs;
using Carcass.SignalR.Messages;
using Carcass.SignalR.Publishers.Abstracts;
using Carcass.SignalR.Targeting;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassSignalR(options =>
{
    options.ReceiveMethodName = "ReceiveMessage";
    options.EnableMetrics = true;
});
services.AddCarcassSignalRPublisher<OrdersHub>();

IHubPublisher<OrdersHub> publisher = serviceProvider.GetRequiredService<IHubPublisher<OrdersHub>>();
await publisher.PublishAsync(
    HubMessageEnvelope<OrderSnapshot>.Create(snapshot, correlationId: "correlation-1", tenantId: "tenant-a"),
    HubTarget.Group("orders")
);
```

```csharp
using Carcass.SignalR.Hubs;

public sealed class OrdersHub : CarcassHub
{
    public async Task SubscribeToOrdersAsync()
    {
        await AddToTenantGroupAsync("orders");
    }
}
```

## Dependency Injection

- `AddCarcassSignalR` registers SignalR with the Carcass error filter, `IHubConnectionTracker`, `HubMetrics`, `IHubMetrics`, `IHubMessageValidator`, `TenantHubUserIdProvider`, and `IHubOutboxDispatcher`.
- `AddCarcassSignalRTenant<TTenant>` registers the `TenantHubFilter<TTenant>` invocation filter.
- `AddCarcassSignalRPublisher<THub>` registers `IHubPublisher<THub>` for a hub type.

Call `AddCarcassSignalR` before registering tenant filters and publishers. `AddCarcassSignalRTenant<TTenant>` requires a registered tenant store and tenant scope factory from `Carcass.Multitenancy.Core`.

## Configuration and Options

`CarcassSignalROptions` controls runtime behavior.

| Option                    | Default          | Purpose                                                            |
| ------------------------- | ---------------- | ------------------------------------------------------------------ |
| `ReceiveMethodName`       | `ReceiveMessage` | Client method invoked with the message envelope.                   |
| `IncludeExceptionDetails` | `false`          | Adds original exception messages to safe hub errors.               |
| `EnableMetrics`           | `true`           | Records publication, invocation, error, retry, and outbox metrics. |

## Targeting and Tenant Isolation

`HubTarget` supports the following targets:

- `HubTarget.All()` targets the tenant-wide all-connections group.
- `HubTarget.Group("orders")` targets a tenant-scoped group.
- `HubTarget.User("user-1")` targets a tenant-scoped user.
- `HubTarget.Connection("connection-1")` targets one connection and validates tenant ownership when tracking is enabled.
- `HubTarget.Connections(ids)` targets multiple connections.
- `HubTarget.ExcludeConnection("connection-1")` targets all tenant connections except one.

`TenantGroups` formats scoped group and user identifiers. `HubConnectionTracker` stores connection metadata, group membership, and authentication refresh state. `TenantHubUserIdProvider` scopes SignalR user identifiers by tenant when a tenant context is available.

## Hubs and Filters

- `CarcassHub` is the base hub with authorization metadata, connection tracking, tenant group helpers, and lifecycle metrics.
- `CarcassHub<TTenant>` is the tenant-typed hub base.
- `CarcassHubErrorFilter` validates arguments and maps validation, argument, authorization, not-found, cancellation, and unhandled exceptions to safe `HubException` messages.
- `TenantHubFilter<TTenant>` loads the connection tenant and opens an ambient tenant scope for each hub invocation.
- `CarcassHub.OnAuthenticationRefreshedAsync` updates tracked user and tenant identifiers after SignalR authentication refresh.

## Messages and Validation

`HubMessageEnvelope<T>` carries `Id`, `Type`, `Version`, `Timestamp`, `CorrelationId`, `TenantId`, `UserId`, and `Payload`.

`HubMessageValidator` validates envelope metadata and payload DataAnnotations annotations, and validates hub method arguments. Invalid messages throw `ValidationException`.

## Outbox and Reliability

`IHubPublisher<THub>.PublishViaOutboxAsync` serializes a SignalR command into `IOutboxStore`. `HubOutboxDispatcher` reads `Carcass.SignalR` outbox messages, recreates the publisher, and dispatches the envelope. Outbox publishing requires registered `IOutboxStore` and `ISerializationProvider` services.

## Observability and Testing

- `HubMetrics` publishes counters through the `Carcass.SignalR` meter.
- `IHubMetrics.GetSnapshot()` returns in-process counters for tests and diagnostics.
- `RecordingHubPublisher<THub>` records publications without sending them for test scenarios.

## Limitations

- The package requires a tenant identifier for SignalR publication.
- Connection tracking and metrics are in-process and are not distributed across server instances.
- SignalR backplane configuration remains an application responsibility.
- Outbox dispatch requires an outbox store processor to call `IHubOutboxDispatcher.DispatchAsync`.
- The package does not configure authentication. It integrates with ASP.NET Core authentication and authorization.

## Related Packages

- [Carcass.Data.Core](../Data/Carcass.Data.Core/README.md)
- [Carcass.Multitenancy.Core](../Multitenancy/Carcass.Multitenancy.Core/README.md)
- [Packages and Dependency Injection](../../docs/packages.md)
