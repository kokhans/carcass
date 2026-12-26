# SignalR

`Carcass.SignalR` provides typed hubs, publishers, message envelopes, tenant-scoped targeting, connection tracking, validation, safe error mapping, transactional outbox dispatch, metrics, authentication refresh support, and a recording publisher for tests.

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

`AddCarcassSignalR` registers:

- SignalR with the Carcass error filter.
- `IHubConnectionTracker` and `HubConnectionTracker`.
- `IHubMetrics` and `HubMetrics`.
- `IHubMessageValidator` and `HubMessageValidator`.
- `TenantHubUserIdProvider`.
- `IHubOutboxDispatcher` and `HubOutboxDispatcher`.

Call `AddCarcassSignalR` before tenant filters and publishers. `AddCarcassSignalRTenant<TTenant>` requires the tenant store and tenant scope factory from `Carcass.Multitenancy.Core`.

## Hub Definition

`CarcassHub` is an authorized base hub with connection tracking, tenant group helpers, and lifecycle metrics.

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

Use `CarcassHub<TTenant>` when the hub needs the tenant type in its API. `CarcassHub` tracks connections on `OnConnectedAsync`, assigns the tenant group `TenantGroups.All(tenantId)`, and removes connection metadata on disconnect.

`AddToTenantGroupAsync` and `RemoveFromTenantGroupAsync` require an ambient tenant context. A connection without a tenant cannot join a tenant-scoped group.

## Publishing

`IHubPublisher<THub>` publishes typed envelopes directly or through the outbox.

```csharp
using Carcass.SignalR.Messages;
using Carcass.SignalR.Publishers.Abstracts;
using Carcass.SignalR.Targeting;

IHubPublisher<OrdersHub> publisher =
    serviceProvider.GetRequiredService<IHubPublisher<OrdersHub>>();

OrderSnapshot snapshot = new(orderId, "Placed");
await publisher.PublishAsync(
    HubMessageEnvelope<OrderSnapshot>.Create(
        snapshot,
        correlationId: "correlation-1",
        tenantId: "tenant-a",
        userId: "user-1"
    ),
    HubTarget.Group("orders")
);
```

`PublishViaOutboxAsync` stores a `HubOutboxCommand` in `IOutboxStore`. The outbox processor must call `IHubOutboxDispatcher.DispatchAsync` for messages of type `Carcass.SignalR`.

```csharp
await publisher.PublishViaOutboxAsync(
    HubMessageEnvelope<OrderSnapshot>.Create(snapshot),
    HubTarget.User("user-1")
);
```

Outbox publishing requires registered `IOutboxStore` and `ISerializationProvider` services.

## Targeting

| Target                                        | Meaning                                                  |
| --------------------------------------------- | -------------------------------------------------------- |
| `HubTarget.All()`                             | All connections in the current tenant                    |
| `HubTarget.Group("orders")`                   | Tenant-scoped group                                      |
| `HubTarget.User("user-1")`                    | Tenant-scoped user                                       |
| `HubTarget.Connection("connection-1")`        | One connection, with tenant ownership check when tracked |
| `HubTarget.Connections(ids)`                  | Multiple connections                                     |
| `HubTarget.ExcludeConnection("connection-1")` | All tenant connections except one                        |

`TenantGroups` scopes group and user identifiers by tenant. Never send a tenant-scoped message to a raw SignalR group name; always use `TenantGroups` or `HubTarget` helpers.

## Message Envelopes

`HubMessageEnvelope<TPayload>` carries:

- `Id` generated as a `Guid`.
- `Type` defaulted to the payload type name.
- `Version` defaulted to `1`.
- `Timestamp` in UTC.
- `CorrelationId`, `TenantId`, and `UserId`.
- Required `Payload`.

Use `Create` to construct envelopes with explicit metadata:

```csharp
HubMessageEnvelope<OrderSnapshot> envelope = HubMessageEnvelope<OrderSnapshot>.Create(
    snapshot,
    correlationId: correlationIdAccessor.TryGetCorrelationId(),
    tenantId: tenantIdAccessor.TryGetTenantId(),
    userId: userIdAccessor.TryGetUserId()
);
```

## Validation and Safe Errors

`HubMessageValidator` validates envelope metadata and DataAnnotations on the payload and validates hub method arguments. Invalid input throws `ValidationException`.

`CarcassHubErrorFilter` maps:

- Validation failures to safe `HubException` messages.
- Argument errors to safe `HubException` messages.
- Authorization failures to safe `HubException` messages.
- Missing resources and not-found failures to safe `HubException` messages.
- Cancellation to structured cancellation behavior.
- Unhandled exceptions to a generic error unless `IncludeExceptionDetails` is enabled.

Do not expose stack traces, database errors, or internal prompts to clients.

## Tenant Isolation

`TenantHubFilter<TTenant>` loads the connection tenant and opens an ambient tenant scope for each hub invocation. It restores the previous scope when the invocation completes.

Tenant-aware publication enforces:

- Every publication requires a tenant identifier.
- Group and user scopes are namespaced by tenant.
- Connection targets validate tenant ownership when the connection is tracked.
- Excluding a connection applies only within the tenant.

## Metrics and Testing

`HubMetrics` records publication, invocation, error, retry, and outbox counters through the `Carcass.SignalR` meter. `IHubMetrics.GetSnapshot()` returns in-process counters for tests and diagnostics.

`RecordingHubPublisher<THub>` records publications without sending them:

```csharp
RecordingHubPublisher<OrdersHub> publisher = new();
await publisher.PublishAsync(envelope, HubTarget.Group("orders"));
RecordedHubPublication recorded = publisher.Publications.ShouldHaveSingleItem();
recorded.ViaOutbox.ShouldBeFalse();
```

## Authentication Refresh

`CarcassHub.OnAuthenticationRefreshedAsync` updates tracked user and tenant identifiers after SignalR authentication refresh. Keep the tracker and tenant context consistent so later publications use the new identity.

## Limitations

- Connection tracking and metrics are process-local; they are not distributed across server instances.
- SignalR backplane configuration remains an application responsibility.
- The package does not configure authentication. Integrate ASP.NET Core authentication and authorization.
- Outbox delivery requires an outbox processor that dispatches `Carcass.SignalR` messages through `IHubOutboxDispatcher`.
- The package requires a tenant identifier for tenant-scoped publication.

