# AOT and Trimming

Carcass keeps event replay and registration free from runtime type lookup. Trimming and Native AOT applications can use source-generated serializers and explicit registration delegates.

## Reflection Boundaries

`ISerializationProvider` and `SystemTextJsonProvider` expose reflection-based generic and `Type` overloads for general application use. Those methods are annotated with:

- `[RequiresUnreferencedCode]`
- `[RequiresDynamicCode]`

The analyzer reports `IL2026` and `IL3050` when a trimmed or AOT-published application calls them. The same applies to the convenience domain event registration overloads without explicit delegates.

Event replay itself never calls `Type.GetType` or reads assembly-qualified type names. Replay resolves event types only through `IDomainEventTypeRegistry`.

## Source-Generated Event Registration

Define a source-generated JSON context:

```csharp
using System.Text.Json.Serialization;
using Carcass.Data.Core.Domain.DomainEvents;

public sealed record OrderPlaced(Guid OrderId, decimal Amount) : IDomainEvent;

[JsonSerializable(typeof(OrderPlaced))]
public sealed partial class OrdersJsonContext : JsonSerializerContext;
```

Register the event with explicit delegates:

```csharp
using System.Text.Json;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassEventSourcingDomainEvents();
services.AddCarcassDomainEvent<OrderPlaced>(
    "orders.order-placed",
    1,
    serializer: static (_, domainEvent) =>
        JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
    deserializer: static (_, payload) =>
        JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
);
```

The explicit `Register<TEvent>` and `AddCarcassDomainEvent<TEvent>` overloads accept both serializer and deserializer delegates. The serializer provider argument is available for custom providers but is not used by source-generated delegates.

## Native AOT Smoke Sample

`samples/Carcass.AotSmoke` publishes with:

```xml
<PublishAot>true</PublishAot>
<IsTrimmable>true</IsTrimmable>
<RuntimeIdentifiers>linux-x64;osx-arm64;win-x64</RuntimeIdentifiers>
```

The explicit runtime identifier list keeps the committed lock file consistent when the solution is restored in locked mode on CI and developer hosts.

It exercises:

- Explicit domain event registration.
- Source-generated event serialization and deserialization.
- Dependency injection through `AddCarcassHttp` and `AddCarcassEventSourcingDomainEvents`.
- A minimal API endpoint that processes a registered event and returns a source-generated JSON response.

Publish and run:

```bash
dotnet publish samples/Carcass.AotSmoke/Carcass.AotSmoke.csproj \
  -c Release \
  -r osx-arm64 \
  --self-contained true \
  -o /tmp/carcass-aot
/tmp/carcass-aot/Carcass.AotSmoke
```

A successful run prints `Carcass AOT smoke passed.` The publish should produce no trimming or AOT analyzer errors. Native toolchain diagnostics from Clang or Xcode are separate from .NET trimming analysis.

## Trimming Checklist

- Register every event with explicit source-generated serializer delegates.
- Use `JsonSerializerContext` for request, response, event, snapshot, and outbox payloads where Native AOT is required.
- Avoid `Type.GetType`, `Assembly.GetType`, dynamic compilation, and reflection-based serializer overloads on AOT paths.
- Keep minimal API request and response delegates statically typed.
- Avoid runtime handler discovery or assembly scanning.
- Verify startup registration time and reflection use in tests.
- Publish with the target runtime identifier and run the binary, not only the framework-dependent build.

## Feature Scope

Carcass core packages avoid reflection in routine domain, event registration, and replay paths. Some integrations rely on platform features that have their own trimming requirements:

- OpenAPI XML documentation scanning.
- EF Core model building and migrations.
- MongoDB driver reflection over document types.
- DataAnnotations validation metadata.

The AOT smoke proves the core registration, serialization, DI, and minimal API path. Expand AOT verification when an application adds other packages or custom serializers.

## Lock Files and CI

Publishing with a runtime identifier can update runtime-specific restore state for referenced projects. Keep Native AOT publishing in a dedicated CI job or run a normal `dotnet restore Carcass.slnx` before committing lock files. CI should still verify `dotnet restore Carcass.slnx --locked-mode` before publishing.

