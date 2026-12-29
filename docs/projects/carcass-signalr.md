# Carcass.SignalR

`Carcass.SignalR` provides typed SignalR hubs and publishers with message envelopes, tenant-scoped targeting, connection tracking, validation, safe error mapping, outbox dispatch, metrics, authentication refresh support, and a recording publisher for tests.

## Install

```bash
dotnet add package Carcass.SignalR
```

## Registration

```csharp
using Carcass.SignalR.Options;
using Carcass.SignalR.Publishers.Abstracts;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassSignalR(options =>
{
    options.ReceiveMethodName = "ReceiveMessage";
    options.IncludeExceptionDetails = false;
    options.EnableMetrics = true;
});
services.AddCarcassSignalRTenant<MyTenant>();
services.AddCarcassSignalRPublisher<OrdersHub>();
```

Registration order:

1. `AddCarcassSignalR`.
2. Tenant store and scope factory from `Carcass.Multitenancy.Core`.
3. `AddCarcassSignalRTenant<TTenant>` when hub invocations need tenant scopes.
4. `AddCarcassSignalRPublisher<THub>` for each hub type.

## Services

`AddCarcassSignalR` registers:

- SignalR with `CarcassHubErrorFilter`.
- `IHubConnectionTracker` and `HubConnectionTracker`.
- `IHubMetrics` and `HubMetrics`.
- `IHubMessageValidator` and `HubMessageValidator`.
- `TenantHubUserIdProvider`.
- `IHubOutboxDispatcher` and `HubOutboxDispatcher`.

## Hubs

```csharp
using Carcass.SignalR.Hubs;

public sealed class OrdersHub : CarcassHub
{
    public Task SubscribeToOrdersAsync() =>
        AddToTenantGroupAsync("orders");

    public Task UnsubscribeFromOrdersAsync() =>
        RemoveFromTenantGroupAsync("orders");
}
```

`CarcassHub` is marked `[Authorize]` and provides:

- `TenantId` from tracked connection metadata or `ITenantIdAccessor`.
- `OnConnectedAsync` connection registration and tenant all-connections group.
- `OnDisconnectedAsync` connection removal.
- `OnAuthenticationRefreshedAsync` identity refresh tracking.
- `AddToTenantGroupAsync` and `RemoveFromTenantGroupAsync`.
- `GetHubService<TService>()` for request-scoped services.

Use `CarcassHub<TTenant>` when a hub needs the tenant type.

## Publishers and Envelopes

```csharp
using Carcass.SignalR.Messages;
using Carcass.SignalR.Publishers.Abstracts;
using Carcass.SignalR.Targeting;

IHubPublisher<OrdersHub> publisher =
    serviceProvider.GetRequiredService<IHubPublisher<OrdersHub>>();

OrderSnapshot snapshot = new(orderId, "Placed");
HubMessageEnvelope<OrderSnapshot> envelope = HubMessageEnvelope<OrderSnapshot>.Create(
    snapshot,
    correlationId: "correlation-1",
    tenantId: "tenant-a",
    userId: "user-1"
);

await publisher.PublishAsync(envelope, HubTarget.Group("orders"));
```

Envelope properties:

| Property        | Default           | Purpose            |
| --------------- | ----------------- | ------------------ |
| `Id`            | New `Guid`        | Message identity   |
| `Type`          | Payload type name | Message type       |
| `Version`       | `1`               | Schema version     |
| `Timestamp`     | UTC now           | Creation timestamp |
| `CorrelationId` | `null`            | Trace correlation  |
| `TenantId`      | `null`            | Tenant scope       |
| `UserId`        | `null`            | User scope         |
| `Payload`       | Required          | Typed payload      |

## Targets

- `HubTarget.All()`
- `HubTarget.Group("orders")`
- `HubTarget.User("user-1")`
- `HubTarget.Connection("connection-1")`
- `HubTarget.Connections(connectionIds)`
- `HubTarget.ExcludeConnection("connection-1")`

`TenantGroups` formats tenant-scoped group and user identifiers. Connection targets validate tenant ownership when tracking is enabled.

## Outbox Publishing

`IHubPublisher<THub>.PublishViaOutboxAsync` serializes a `HubOutboxCommand` into `IOutboxStore`. `HubOutboxDispatcher.DispatchAsync` reads the command, resolves the publisher, and publishes the envelope.

```csharp
await publisher.PublishViaOutboxAsync(envelope, HubTarget.User("user-1"));
```

Requirements:

- Registered `IOutboxStore`.
- Registered `ISerializationProvider`.
- Outbox processor handler calling `IHubOutboxDispatcher.DispatchAsync`.
- Tenant context on the outbox processing scope.

## Validation and Error Mapping

`HubMessageValidator` validates:

- Envelope identifiers, type, version, timestamp, tenant, user, and correlation values.
- Payload DataAnnotations.
- Hub method arguments.

`CarcassHubErrorFilter` maps validation, argument, authorization, not-found, cancellation, and unhandled errors to safe `HubException` messages. `IncludeExceptionDetails` is false by default.

## Metrics

`HubMetrics` emits through the `Carcass.SignalR` meter and exposes an in-process snapshot through `IHubMetrics.GetSnapshot()`. Metrics cover publications, invocations, errors, retries, and outbox dispatch.

## Testing

```csharp
using Carcass.SignalR.Publishers;

RecordingHubPublisher<OrdersHub> publisher = new();
await publisher.PublishAsync(envelope, HubTarget.Group("orders"));

RecordedHubPublication recorded = publisher.Publications.ShouldHaveSingleItem();
recorded.Envelope.ShouldBe(envelope);
recorded.Target.ShouldBe(HubTarget.Group("orders"));
recorded.ViaOutbox.ShouldBeFalse();
```

## Limitations

- Connection tracking and metrics are process-local.
- A backplane is not configured by this package.
- Authentication and authorization use ASP.NET Core configuration.
- Tenant publication requires a tenant identifier.
- Outbox delivery requires an outbox processor to invoke `IHubOutboxDispatcher`.

## Checklist

- Register tenant services before tenant hub filters.
- Send only safe payloads and safe error messages.
- Scope groups and user identifiers by tenant.
- Validate envelope and payload metadata.
- Confirm outbox dispatch uses a fresh scope and restored tenant context.
- Add tests with `RecordingHubPublisher<THub>`.

