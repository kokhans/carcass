# Carcass.Multitenancy.Core

`Carcass.Multitenancy.Core` provides framework-agnostic tenant modeling, ambient context, nested scopes, tenant providers, resolution strategies, tenant stores, and tenant-specific options.

## Install

```bash
dotnet add package Carcass.Multitenancy.Core
```

## Tenant Model

```csharp
using Carcass.Multitenancy.Core.Entities.Abstracts;

public sealed class MyTenant : ITenant
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public bool IsActive { get; init; } = true;

    public IReadOnlyDictionary<string, object?> Metadata { get; init; } =
        new Dictionary<string, object?>();
}
```

`ITenant` exposes the tenant identifier used by accessors, stores, metadata, and data providers. `IsActive` is checked by `TenantProvider<TTenant>` when the default tenant contract supports it.

## Registration and Builder

```csharp
using Carcass.Multitenancy.Core.Builders;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.Stores;
using Microsoft.Extensions.DependencyInjection;

TenantBuilder<MyTenant> builder = services.AddCarcassMultitenancy<MyTenant>();
builder
    .WithTenantResolutionStrategy<MyResolutionStrategy>()
    .WithTenantStore<InMemoryTenantStore<MyTenant>>()
    .WithTenantResolutionOptions(new TenantResolutionOptions
    {
        RequireTenant = true,
        RejectConflictingTenants = true
    });
```

`AddCarcassMultitenancy<TTenant>` registers:

- Singleton `TenantAccessor<TTenant>`.
- `ITenantAccessor<TTenant>` and `ITenantScopeFactory<TTenant>`.
- Core `ITenantIdAccessor` backed by the accessor.
- `TenantResolutionOptions`.
- Transient `TenantProvider<TTenant>` and `ITenantProvider<TTenant>`.

Builder methods:

- `WithTenantResolutionStrategy<TStrategy>()` adds one strategy in evaluation order.
- `WithTenantStore<TStore>()` registers the tenant store.
- `WithTenantResolutionOptions(options)` configures strict resolution.
- `WithTenantOptions<TOptions>(factory)` registers tenant options from a factory.
- `WithTenantOptions<TOptions>(configuration, sectionPath)` binds tenant sections by identifier.

## Tenant Accessor and Scopes

`TenantAccessor<TTenant>` stores the current tenant in `AsyncLocal` state and implements:

- `ITenantAccessor<TTenant>` with `TryGetTenantId`, `GetTenant`.
- `ITenantScopeFactory<TTenant>` with `RunAsync`.
- Core `ITenantIdAccessor`.

```csharp
using Carcass.Multitenancy.Core.Accessors.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;

ITenantScopeFactory<MyTenant> scopeFactory =
    serviceProvider.GetRequiredService<ITenantScopeFactory<MyTenant>>();
ITenantAccessor<MyTenant> accessor =
    serviceProvider.GetRequiredService<ITenantAccessor<MyTenant>>();

await scopeFactory.RunAsync(tenant, async () =>
{
    MyTenant? current = accessor.TryGetTenant();
    string? tenantId = accessor.TryGetTenantId();
    await RunWorkAsync(tenantId);
});
```

Nested scopes restore the prior tenant:

```csharp
await scopeFactory.RunAsync(tenantA, async () =>
{
    await scopeFactory.RunAsync(tenantB, async () =>
    {
        accessor.TryGetTenantId().ShouldBe("tenant-b");
    });

    accessor.TryGetTenantId().ShouldBe("tenant-a");
});
```

Concurrent scopes remain isolated because state is propagated through `AsyncLocal`.

## Tenant Stores and Providers

`ITenantStore<TTenant>` loads and lists tenants. `InMemoryTenantStore<TTenant>` provides a simple test and development store.

```csharp
using Carcass.Multitenancy.Core.Stores;
using Carcass.Multitenancy.Core.Stores.Abstracts;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassInMemoryTenantStore<MyTenant>();

ITenantStore<MyTenant> store =
    serviceProvider.GetRequiredService<ITenantStore<MyTenant>>();
await store.SaveTenantAsync(new MyTenant
{
    Id = "tenant-a",
    Name = "Alpha",
    IsActive = true,
    Metadata = new Dictionary<string, object?>()
});
```

`TenantProvider<TTenant>`:

1. Evaluates registered `ITenantResolutionStrategy` instances in order.
2. Rejects missing values when `RequireTenant` is true.
3. Rejects conflicting values when `RejectConflictingTenants` is true.
4. Loads and validates the tenant through `ITenantStore<TTenant>`.
5. Throws `TenantResolutionException` for missing, inactive, or conflicting tenants.

## Resolution Strategies

`ITenantResolutionStrategy` returns a tenant identifier from the current context. `CompositeTenantResolutionStrategy` evaluates a list of strategies and returns the first resolved value.

`Carcass.Multitenancy.AspNetCore` provides HTTP strategies. Non-HTTP hosts implement `ITenantResolutionStrategy` from queue headers, message metadata, job payloads, or execution context.

## Tenant Options

Factory binding:

```csharp
builder.WithTenantOptions<TenantSettings>(tenantId => new TenantSettings
{
    Name = tenantId,
    RetryCount = 3
});
```

Configuration binding:

```json
{
    "Tenancy": {
        "tenant-a": {
            "Name": "Alpha",
            "RetryCount": 3
        }
    }
}
```

```csharp
builder.WithTenantOptions<TenantSettings>(configuration, "Tenancy");
ITenantOptions<TenantSettings> options =
    serviceProvider.GetRequiredService<ITenantOptions<TenantSettings>>();
```

`ITenantOptions<TOptions>.Get(tenantId)` binds and validates the tenant section. Missing or invalid sections throw `InvalidOperationException` with the tenant identifier and validation details.

## Failure Behavior

- Missing required tenant: `TenantResolutionException`.
- Conflicting tenant sources: `TenantResolutionException`.
- Inactive or unknown tenant: `TenantResolutionException`.
- Missing or invalid options section: `InvalidOperationException`.
- Invalid tenant identifier passed to provider: `ArgumentException`.

## Limits and Checklist

- This package has no ASP.NET Core dependency.
- The ambient accessor is singleton but stores state per async execution context.
- Use `RunAsync` for background jobs and parallel work.
- Do not copy tenant values between threads without a scope.
- Register exactly one tenant store for production resolution.
- Test nested scopes, concurrent scopes, missing tenants, inactive tenants, and conflict rejection.

