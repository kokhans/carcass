# Metadata

`Carcass.Metadata` provides validated metadata storage and ad-hoc metadata accessors. The built-in store is process-local, thread-safe, and tenant-aware. Applications that need durable metadata implement `IMetadataStore`.

## Registration

```csharp
using Carcass.Metadata.Accessors.AdHoc;
using Carcass.Metadata.Options;
using Carcass.Metadata.Stores.Abstracts;
using Carcass.Metadata.Validation;
using Carcass.Metadata.Validation.Abstracts;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassInMemoryMetadataStore();
services.AddCarcassAdHocMetadataAccessor(AdHocMetadataResolutionStrategy.ReplaceWithAdHoc);
services.AddSingleton<IMetadataValidator>(new MetadataValidator(new MetadataValidationOptions
{
    MaxKeyLength = 128,
    MaxStringValueLength = 4096
}));
```

`AddCarcassInMemoryMetadataStore` registers `IMetadataStore` and the default `IMetadataValidator`. `AddCarcassAdHocMetadataAccessor` registers the scoped `IAdHocMetadataAccessor`.

## Metadata Store

`IMetadataStore` provides:

```csharp
public interface IMetadataStore
{
    Task AddOrUpdateMetadataAsync(string key, object? value, CancellationToken cancellationToken = default);
    Task DeleteMetadataAsync(string key, CancellationToken cancellationToken = default);
    Task<ReadOnlyDictionary<string, object?>> GetMetadataAsync(CancellationToken cancellationToken = default);
}
```

Example:

```csharp
IMetadataStore store = serviceProvider.GetRequiredService<IMetadataStore>();
await store.AddOrUpdateMetadataAsync("environment", "production");
await store.AddOrUpdateMetadataAsync("region", "eu-west-1");
ReadOnlyDictionary<string, object?> metadata = await store.GetMetadataAsync();
```

The built-in store keeps values as in-memory objects. It does not serialize values and does not persist them across process restarts.

## Validation

`MetadataValidator` validates keys and values before they reach the store.

Limits:

- Key cannot be null or white space.
- Key length cannot exceed `MaxKeyLength`.
- String values cannot exceed `MaxStringValueLength`.
- Entry count limits prevent uncontrolled growth.

Validation failures throw `ArgumentException` with the failing key and limit.

## Tenant Isolation

When `ITenantIdAccessor` is registered, `InMemoryMetadataStore` partitions data by tenant identifier and keeps the global scope separate.

- No active tenant: global metadata.
- Active tenant: tenant metadata for that identifier.
- Different tenants: isolated metadata stores.
- `Carcass.Multitenancy.Core` registers the core `ITenantIdAccessor`, so metadata participates in ambient tenant scopes automatically.

The store resolves `ITenantIdAccessor` from the current DI scope to avoid captive scoped dependencies. Do not resolve a tenant-scoped metadata store in a singleton and reuse it across tenants.

## Ad-Hoc Metadata

`IAdHocMetadataAccessor` combines persisted metadata with values supplied for the current accessor instance.

```csharp
using Carcass.Metadata.Accessors.AdHoc.Abstracts;

IAdHocMetadataAccessor accessor =
    scope.ServiceProvider.GetRequiredService<IAdHocMetadataAccessor>();

accessor.WithAdHocMetadata("requestSource", "checkout-api");
ReadOnlyDictionary<string, object?> metadata = await accessor.GetMetadataAsync();
```

Conflict strategies:

- `ReplaceWithAdHoc`: the ad-hoc value replaces a persisted value with the same key.
- `LeavePersisted`: the persisted value wins.
- `ThrowsException`: the accessor throws `InvalidOperationException` on a conflicting key.

Ad-hoc metadata is scoped to the accessor instance. Use it for request or operation context, not durable configuration.

## Layer Flow

```mermaid
sequenceDiagram
    participant Handler
    participant Accessor as IAdHocMetadataAccessor
    participant Store as IMetadataStore
    participant Tenant as ITenantIdAccessor

    Handler->>Accessor: WithAdHocMetadata
    Handler->>Accessor: GetMetadataAsync
    Accessor->>Store: GetMetadataAsync
    Store->>Tenant: TryGetTenantId
    Store-->>Accessor: Persisted metadata
    Accessor-->>Handler: Merged metadata
```

## Implementation Rules

- Use metadata for descriptive key-value context; use typed options or domain state for business configuration.
- Do not store secrets in metadata.
- Implement `IMetadataStore` for durable or distributed storage and keep the same validation contract.
- Keep tenant isolation in every custom store implementation.
- Return defensive copies from custom stores; callers receive a read-only dictionary view.
- Design metadata keys as stable lowercase names and document value types.

