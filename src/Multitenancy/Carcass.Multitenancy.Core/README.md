# Carcass.Multitenancy.Core

Framework-agnostic tenant model, ambient tenant context, scopes, stores, options, and resolution contracts for Carcass applications.

## Installation

```bash
dotnet add package Carcass.Multitenancy.Core
```

## Quickstart

Implement `ITenant` on your tenant type, then register multitenancy with native dependency injection.

```csharp
using Carcass.Multitenancy.Core.Builders;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Extensions;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.Options.Abstracts;
using Carcass.Multitenancy.Core.ResolutionStrategies.Abstracts;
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

```csharp
using Carcass.Multitenancy.Core.Accessors.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;

ITenantScopeFactory<MyTenant> scopeFactory = serviceProvider.GetRequiredService<ITenantScopeFactory<MyTenant>>();
ITenantAccessor<MyTenant> tenantAccessor = serviceProvider.GetRequiredService<ITenantAccessor<MyTenant>>();
await scopeFactory.RunAsync(tenant, async () =>
{
    string? tenantId = tenantAccessor.TryGetTenantId();
    await RunTenantWorkAsync(tenantId);
});
```

## Dependency Injection

- `AddCarcassMultitenancy<TTenant>` registers the ambient `TenantAccessor<TTenant>`, `ITenantAccessor<TTenant>`, `ITenantScopeFactory<TTenant>`, Core `ITenantIdAccessor`, and `TenantProvider<TTenant>`.
- `WithTenantResolutionStrategy<TStrategy>` adds a resolution strategy in evaluation order.
- `WithTenantStore<TStore>` registers a tenant store.
- `WithTenantResolutionOptions` configures strict missing and conflicting tenant handling.
- `WithTenantOptions<TOptions>(factory)` registers tenant-specific options.
- `WithTenantOptions<TOptions>(configuration, sectionPath)` binds tenant options from configuration sections keyed by tenant identifier.
- `AddCarcassInMemoryTenantStore<TTenant>` and `AddCarcassTenantProvider<TTenant>` provide standalone registrations.

## Tenant Context and Scopes

`TenantAccessor<TTenant>` stores the current tenant in `AsyncLocal` state and implements `ITenantAccessor<TTenant>`, `ITenantScopeFactory<TTenant>`, and Core `ITenantIdAccessor`.

- Nested scopes restore the previous tenant when disposed.
- Concurrent scopes keep tenant state isolated.
- `ITenantScopeFactory<TTenant>.RunAsync` restores ambient state after background work completes.
- `TenantResolutionException` reports missing, inactive, or conflicting tenant resolution.

## Configuration and Tenant Options

Configuration binding reads child sections keyed by tenant identifier.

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
ITenantOptions<TenantSettings> options = serviceProvider.GetRequiredService<ITenantOptions<TenantSettings>>();
TenantSettings alpha = options.Get("tenant-a");
```

Options are validated with DataAnnotations. Missing or invalid sections throw `InvalidOperationException` with the tenant identifier and validation details.

## Limitations

- Native dependency injection does not override arbitrary service registrations per tenant.
- Use tenant options, tenant-aware factories, or explicit application code for tenant-specific services.
- This package has no ASP.NET Core dependency and does not perform HTTP resolution. Use `Carcass.Multitenancy.AspNetCore` for HTTP hosts.

## Related Packages

- [Carcass.Multitenancy.AspNetCore](../Carcass.Multitenancy.AspNetCore/README.md)
- [Carcass.Data.Core](../../Data/Carcass.Data.Core/README.md)
- [Packages and Dependency Injection](../../../docs/packages.md)
