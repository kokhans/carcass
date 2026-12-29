# Carcass.Metadata

`Carcass.Metadata` provides validated, thread-safe in-memory metadata storage and conflict-aware ad-hoc metadata accessors with optional tenant isolation.

## Install

```bash
dotnet add package Carcass.Metadata
```

## Registration

```csharp
using Carcass.Metadata.Accessors.AdHoc;
using Carcass.Metadata.Options;
using Carcass.Metadata.Validation;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassInMemoryMetadataStore();
services.AddCarcassAdHocMetadataAccessor(AdHocMetadataResolutionStrategy.ReplaceWithAdHoc);
services.AddSingleton<IMetadataValidator>(new MetadataValidator(new MetadataValidationOptions
{
    MaxKeyLength = 128,
    MaxStringValueLength = 4096
}));
```

`AddCarcassInMemoryMetadataStore` registers `IMetadataStore` and the default validator. `AddCarcassAdHocMetadataAccessor` registers the scoped `IAdHocMetadataAccessor`.

## Metadata Store Contract

```csharp
using Carcass.Metadata.Stores.Abstracts;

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
string? region = metadata["region"] as string;
```

## Validation

`MetadataValidationOptions` controls:

- `MaxKeyLength`, default 256.
- `MaxStringValueLength`, default 16384.
- Entry count limits.

`MetadataValidator` rejects missing keys, overlong keys, overlong string values, and invalid entry counts with `ArgumentException`. Replace the registered `IMetadataValidator` when application limits differ.

Do not store unbounded values or secrets in metadata.

## Tenant Isolation

When `ITenantIdAccessor` is registered, metadata is partitioned by tenant identifier and global metadata remains separate.

- No ambient tenant: global scope.
- Active tenant: tenant-specific scope.
- Different tenants: isolated data.
- `Carcass.Multitenancy.Core` registers the ambient `ITenantIdAccessor`.

The in-memory store resolves `ITenantIdAccessor` from the active DI scope, avoiding captive scoped dependencies.

```csharp
await tenantScopeFactory.RunAsync(tenantA, async () =>
{
    await store.AddOrUpdateMetadataAsync("region", "eu-west-1");
});

await tenantScopeFactory.RunAsync(tenantB, async () =>
{
    ReadOnlyDictionary<string, object?> metadata = await store.GetMetadataAsync();
    metadata.ShouldNotContainKey("region");
});
```

## Ad-Hoc Metadata

`IAdHocMetadataAccessor` combines persisted metadata with values attached to the current accessor instance.

```csharp
using Carcass.Metadata.Accessors.AdHoc;
using Carcass.Metadata.Accessors.AdHoc.Abstracts;

IAdHocMetadataAccessor accessor =
    scope.ServiceProvider.GetRequiredService<IAdHocMetadataAccessor>();
accessor.WithAdHocMetadata("requestSource", "checkout-api");
ReadOnlyDictionary<string, object?> combined = await accessor.GetMetadataAsync();
```

Conflict strategies:

| Strategy           | Behavior                                    |
| ------------------ | ------------------------------------------- |
| `ReplaceWithAdHoc` | Ad-hoc value wins                           |
| `LeavePersisted`   | Persisted value wins                        |
| `ThrowsException`  | Conflict throws `InvalidOperationException` |

Ad-hoc metadata is scoped to the accessor instance. Do not use it as durable or cross-request configuration.

## Flow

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
    Store-->>Accessor: Persisted dictionary
    Accessor-->>Handler: Merged dictionary
```

## Limitations

- In-memory storage is process-local and not durable.
- Values are stored as objects and are not serialized.
- No distributed, database, or TTL metadata store is included.
- Ad-hoc metadata exists only inside the current accessor scope.
- Custom stores must preserve validation, tenant isolation, and defensive copies.

## Implementation Checklist

- Choose a metadata key naming convention before writing consumers.
- Validate keys and values at the store boundary.
- Keep tenant context explicit for background work.
- Use `ThrowsException` when silent conflict resolution would hide configuration errors.
- Do not use metadata for secrets or domain state.
- Test global, tenant, and ad-hoc resolution separately.

