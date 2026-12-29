# Carcass.Multitenancy.AspNetCore

`Carcass.Multitenancy.AspNetCore` adds ASP.NET Core tenant resolution strategies, middleware, request features, and `HttpContext` extensions on top of `Carcass.Multitenancy.Core`.

## Install

```bash
dotnet add package Carcass.Multitenancy.AspNetCore
```

## Registration

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Carcass.Multitenancy.AspNetCore.ResolutionStrategies;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.ResolutionStrategies.Abstracts;
using Carcass.Multitenancy.Core.Stores;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

services
    .AddCarcassMultitenancyAspNetCore<MyTenant>()
    .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
    .WithTenantStore<InMemoryTenantStore<MyTenant>>()
    .WithTenantResolutionOptions(new TenantResolutionOptions
    {
        RequireTenant = true,
        RejectConflictingTenants = true
    });

services.AddSingleton<ITenantResolutionStrategy>(provider =>
    new ClaimTenantResolutionStrategy(
        provider.GetRequiredService<IHttpContextAccessor>(),
        "tenant_id"
    )
);
```

The claim strategy constructor requires a claim type, so register it explicitly instead of using the generic `WithTenantResolutionStrategy<TStrategy>` overload.

## Middleware

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Microsoft.AspNetCore.Builder;

app.UseCarcassMultitenancy<MyTenant>();
```

`TenantMiddleware<TTenant>`:

1. Resolves the tenant through `ITenantProvider<TTenant>`.
2. Stores it in `TenantFeature<TTenant>`.
3. Opens an ambient tenant scope for the request.
4. Invokes the next middleware.
5. Restores the previous scope when the request completes.

On resolution failure, the middleware writes an `application/problem+json` HTTP 400 response. Place `UseCarcassMultitenancy<TTenant>()` after `UseAuthentication` when any strategy reads claims, and before `UseAuthorization`, endpoint execution, and `UseCarcassHttp()` when telemetry or logging reads tenant context.

## Resolution Strategies

| Strategy                            | Source                                           |
| ----------------------------------- | ------------------------------------------------ |
| `HeaderTenantResolutionStrategy`    | Configured request header, default `X-Tenant-Id` |
| `PathTenantResolutionStrategy`      | Segment after the configured path prefix         |
| `ClaimTenantResolutionStrategy`     | Configured claim on the authenticated principal  |
| `HostTenantResolutionStrategy`      | Request host                                     |
| `CompositeTenantResolutionStrategy` | First resolved value from child strategies       |

Register strategies in priority order. Use `RejectConflictingTenants` when multiple sources are active and must agree.

## Request Feature and HTTP Extensions

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Microsoft.AspNetCore.Http;

MyTenant? tenant = httpContext.GetTenant<MyTenant>();
```

`GetTenant<TTenant>()` reads from `TenantFeature<TTenant>`. It returns null when the middleware has not run or no tenant was resolved.

## Options

`TenantResolutionOptions` comes from `Carcass.Multitenancy.Core`:

- `RequireTenant`: reject requests without a resolved active tenant.
- `RejectConflictingTenants`: reject strategies that resolve different tenant identifiers.

## Flow

```mermaid
sequenceDiagram
    participant Client
    participant Middleware as TenantMiddleware
    participant Provider as ITenantProvider
    participant Store as ITenantStore
    participant Feature as TenantFeature
    participant Accessor as ITenantAccessor
    participant Endpoint

    Client->>Middleware: Request
    Middleware->>Provider: Resolve
    Provider->>Store: Load tenant
    Store-->>Provider: Tenant
    Provider-->>Middleware: Tenant or exception
    Middleware->>Feature: Set tenant
    Middleware->>Accessor: Open scope
    Middleware->>Endpoint: Invoke
    Endpoint-->>Client: Response
    Middleware->>Accessor: Restore scope
```

## Configuration

| Concern             | Default       | Notes                                                       |
| ------------------- | ------------- | ----------------------------------------------------------- |
| Tenant header       | `X-Tenant-Id` | Configure `HeaderTenantResolutionStrategy` for custom names |
| Tenant path prefix  | None          | Configure prefix on path strategy                           |
| Tenant claim        | None          | Configure claim type on claim strategy                      |
| Missing tenant      | Allowed       | Set `RequireTenant = true` to reject                        |
| Conflicting tenants | Allowed       | Set `RejectConflictingTenants = true` to reject             |

## Failure Modes

- Missing required tenant: HTTP 400 problem response.
- Inactive or unknown tenant: HTTP 400 problem response.
- Conflicting strategies: HTTP 400 problem response when enabled.
- No strategies registered: resolution fails at runtime; register at least one strategy.
- No store registered: DI resolution fails; register a store.
- Claim strategy before authentication: principal claim is unavailable; place middleware after authentication if claim resolution is required.

## Limits and Review Checklist

- Requires `Microsoft.AspNetCore.App`.
- Resolution state is request-scoped.
- Ensure tenant resolution occurs before tenant-aware data, metadata, logging, telemetry, and SignalR filters.
- Never trust tenant headers from untrusted proxies without forwarded-header and network policy controls.
- Test missing tenant, inactive tenant, conflicting strategies, path parsing, claim parsing, and scope restoration.

