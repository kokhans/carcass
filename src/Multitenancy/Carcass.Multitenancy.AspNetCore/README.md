# Carcass.Multitenancy.AspNetCore

ASP.NET Core tenant resolution strategies, middleware, request feature, and `HttpContext` extensions built on `Carcass.Multitenancy.Core`.

## Installation

```bash
dotnet add package Carcass.Multitenancy.AspNetCore
```

## Quickstart

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Carcass.Multitenancy.AspNetCore.Middlewares;
using Carcass.Multitenancy.AspNetCore.ResolutionStrategies;
using Carcass.Multitenancy.Core.Stores;
using Microsoft.Extensions.DependencyInjection;

services
    .AddCarcassMultitenancyAspNetCore<MyTenant>()
    .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
    .WithTenantResolutionStrategy<PathTenantResolutionStrategy>()
    .WithTenantResolutionStrategy<ClaimTenantResolutionStrategy>()
    .WithTenantStore<InMemoryTenantStore<MyTenant>>();

app.UseCarcassMultitenancy<MyTenant>();
```

Register `UseCarcassMultitenancy<MyTenant>()` before authentication, authorization, and endpoint execution so the resolved tenant is available for the entire request.

## Resolution Strategies

- `HeaderTenantResolutionStrategy` reads the configured tenant header, `X-Tenant-Id` by default.
- `PathTenantResolutionStrategy` reads the first segment after the configured path prefix.
- `ClaimTenantResolutionStrategy` reads a tenant claim from the authenticated principal.
- `HostTenantResolutionStrategy` reads the request host.
- `CompositeTenantResolutionStrategy` evaluates strategies in order and returns the first resolved value.

## Middleware Behavior

`TenantMiddleware<TTenant>` resolves the tenant through `ITenantProvider<TTenant>`, stores it in `TenantFeature<TTenant>`, opens an ambient tenant scope for the request, and restores the previous scope when the request completes.

`TenantResolutionOptions` controls strict behavior:

- `RequireTenant` rejects requests without a resolved active tenant with HTTP 400.
- `RejectConflictingTenants` rejects strategies that resolve different tenant identifiers with HTTP 400.
- Resolution failures are written as `application/problem+json` responses.

## HTTP Extensions

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;

MyTenant? tenant = httpContext.GetTenant<MyTenant>();
```

`GetTenant<TTenant>()` reads the tenant from `TenantFeature<TTenant>`.

## Configuration

```csharp
services
    .AddCarcassMultitenancyAspNetCore<MyTenant>()
    .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
    .WithTenantResolutionOptions(new TenantResolutionOptions
    {
        RequireTenant = true,
        RejectConflictingTenants = true
    });
```

The default header name is `X-Tenant-Id`. Customize strategy options through their constructors or application configuration.

## Limitations

- This package requires `Microsoft.AspNetCore.App`.
- Resolution requires at least one registered strategy and a registered tenant store.
- The middleware performs resolution only. It does not provide per-tenant container overrides.
- Use `Carcass.Multitenancy.Core` for non-HTTP hosts and background workers.

## Related Packages

- [Carcass.Multitenancy.Core](../Carcass.Multitenancy.Core/README.md)
- [Carcass.Http](../../Carcass.Http/README.md)
