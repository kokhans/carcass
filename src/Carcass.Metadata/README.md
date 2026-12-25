# Carcass.Metadata

Thread-safe in-memory metadata storage with validation limits, ambient tenant isolation, and conflict-aware ad-hoc metadata accessors.

## Installation

```bash
dotnet add package Carcass.Metadata
```

## Quickstart

```csharp
using Carcass.Metadata.Stores.Abstracts;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassInMemoryMetadataStore();
services.AddCarcassAdHocMetadataAccessor();

IMetadataStore store = serviceProvider.GetRequiredService<IMetadataStore>();
await store.AddOrUpdateMetadataAsync("environment", "production");
IReadOnlyDictionary<string, object?> metadata = await store.GetMetadataAsync();
```

## Dependency Injection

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

- `AddCarcassInMemoryMetadataStore` registers `IMetadataStore` and the default metadata validator.
- `AddCarcassAdHocMetadataAccessor` registers the scoped `IAdHocMetadataAccessor`.
- Register a custom `IMetadataValidator` to override validation limits.

## Configuration

`MetadataValidationOptions` configures key length and string value length limits. Register a custom validator to change defaults.

## Tenant Isolation

When an `ITenantIdAccessor` is registered, the in-memory store scopes keys by tenant identifier and keeps the global scope separate.

- Global metadata is visible when no tenant is active.
- Tenant metadata is isolated by tenant identifier.
- `Carcass.Multitenancy.Core` registers the ambient Core `ITenantIdAccessor`.
- The registered metadata store resolves the accessor from a service scope to avoid captive scoped dependencies.

## Ad-Hoc Metadata

`IAdHocMetadataAccessor` composes persisted metadata with per-accessor overrides using `WithAdHocMetadata`.

- `ReplaceWithAdHoc` uses the ad-hoc value when keys conflict.
- `LeavePersisted` keeps the persisted value when keys conflict.
- `ThrowsException` throws `InvalidOperationException` consistently when keys conflict.

## Validation

`MetadataValidationOptions` controls key length, string value length, and entry count limits. Validation failures throw `ArgumentException`.

## Limitations

- The in-memory store is process-local and is not durable across restarts.
- Values are stored as in-memory objects and are not serialized.
- The package provides no distributed or database-backed metadata store. Applications can implement `IMetadataStore`.
- Ad-hoc metadata is per `IAdHocMetadataAccessor` instance and is not shared between scopes.

## Related Packages

- [Carcass.Core](../Carcass.Core/README.md)
- [Carcass.Multitenancy.Core](../Multitenancy/Carcass.Multitenancy.Core/README.md)
- [Packages and Dependency Injection](../../docs/packages.md)
