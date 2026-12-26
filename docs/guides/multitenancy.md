# Multitenancy

Carcass separates tenant modeling from HTTP resolution. `Carcass.Multitenancy.Core` provides the tenant model, ambient context, nested scopes, stores, options, and resolution contracts. `Carcass.Multitenancy.AspNetCore` adds ASP.NET Core resolution strategies, middleware, request features, and HTTP helpers.

## Tenant Model

Implement `ITenant` on the application tenant type.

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

The same tenant identifier flows through:

- `ITenantIdAccessor` in `Carcass.Core`.
- `TenantAccessor<TTenant>` and `ITenantScopeFactory<TTenant>`.
- `ITenantOptions<TOptions>` for tenant-specific configuration.
- Metadata isolation in `Carcass.Metadata`.
- Event and outbox metadata in data providers.
- Logging scopes and telemetry tags.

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

Use `AddCarcassMultitenancy<TTenant>()` instead for non-HTTP hosts, and implement Core `ITenantResolutionStrategy` for queue, message, or job metadata.

`AddCarcassMultitenancy<TTenant>` registers:

- `TenantAccessor<TTenant>` as a singleton.
- `ITenantAccessor<TTenant>` and `ITenantScopeFactory<TTenant>`.
- `ITenantIdAccessor` pointing to the ambient tenant accessor.
- `TenantProvider<TTenant>` and `ITenantProvider<TTenant>`.
- `TenantResolutionOptions`.

`WithTenantResolutionStrategy<TStrategy>` appends a strategy in evaluation order. `WithTenantStore<TStore>` registers the tenant store.

## Ambient Tenant Context

`TenantAccessor<TTenant>` stores the current tenant in `AsyncLocal` state. Nested scopes restore the previous tenant when disposed, and concurrent scopes remain isolated.

```csharp
using Carcass.Multitenancy.Core.Accessors.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;

ITenantScopeFactory<MyTenant> scopeFactory =
    serviceProvider.GetRequiredService<ITenantScopeFactory<MyTenant>>();
ITenantAccessor<MyTenant> accessor =
    serviceProvider.GetRequiredService<ITenantAccessor<MyTenant>>();

await scopeFactory.RunAsync(tenant, async () =>
{
    string? tenantId = accessor.TryGetTenantId();
    await RunTenantWorkAsync(tenantId);
});
```

Use `RunAsync` for background jobs and message handlers. Do not copy tenant state manually between threads. The scope factory restores the prior ambient value when the work completes or throws.

Nested scope behavior:

```csharp
await scopeFactory.RunAsync(tenantA, async () =>
{
    accessor.TryGetTenant().ShouldNotBeNull().Id.ShouldBe("tenant-a");

    await scopeFactory.RunAsync(tenantB, async () =>
    {
        accessor.TryGetTenant().ShouldNotBeNull().Id.ShouldBe("tenant-b");
    });

    accessor.TryGetTenant().ShouldNotBeNull().Id.ShouldBe("tenant-a");
});
```

## Tenant Resolution

`TenantProvider<TTenant>` evaluates all registered `ITenantResolutionStrategy` instances, validates the active tenant through `ITenantStore<TTenant>`, and applies `TenantResolutionOptions`.

Resolution rules:

1. Strategies execute in registration order.
2. A missing tenant is rejected when `RequireTenant` is true.
3. Different tenant identifiers resolved by multiple strategies are rejected when `RejectConflictingTenants` is true.
4. An inactive or missing tenant record throws `TenantResolutionException`.
5. `TenantResolutionException` is translated to HTTP 400 by the ASP.NET Core middleware.

## ASP.NET Core Resolution Strategies

`Carcass.Multitenancy.AspNetCore` includes:

| Strategy                            | Source                  | Notes                                              |
| ----------------------------------- | ----------------------- | -------------------------------------------------- |
| `HeaderTenantResolutionStrategy`    | Request header          | Default header is `X-Tenant-Id`                    |
| `PathTenantResolutionStrategy`      | URL path prefix         | Reads the segment after the configured prefix      |
| `ClaimTenantResolutionStrategy`     | Authenticated principal | Requires an explicit claim type in its constructor |
| `HostTenantResolutionStrategy`      | Request host            | Matches the host value                             |
| `CompositeTenantResolutionStrategy` | Multiple strategies     | Returns the first resolved value                   |

Register strategies in priority order. Put explicit headers first and host or claim resolution later.

## HTTP Pipeline Flow

```mermaid
sequenceDiagram
    participant Client
    participant TenantMiddleware as TenantMiddleware
    participant Provider as ITenantProvider
    participant Store as ITenantStore
    participant Feature as TenantFeature
    participant Endpoint as Endpoint
    participant Accessor as ITenantIdAccessor

    Client->>TenantMiddleware: HTTP request
    TenantMiddleware->>Provider: Resolve tenant
    Provider->>Store: Load active tenant
    Store-->>Provider: Tenant
    Provider-->>TenantMiddleware: Tenant
    TenantMiddleware->>Feature: Set request tenant
    TenantMiddleware->>Accessor: Open ambient scope
    TenantMiddleware->>Endpoint: Invoke next middleware
    Endpoint-->>Client: Response
    TenantMiddleware->>Accessor: Restore previous scope
```

Register the middleware after authentication when claim resolution is used, and before authorization, endpoint execution, and any middleware that reads tenant-dependent services.

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Microsoft.AspNetCore.Builder;

app.UseCarcassMultitenancy<MyTenant>();
```

Read the resolved tenant from the request feature:

```csharp
using Carcass.Multitenancy.AspNetCore.Extensions;
using Microsoft.AspNetCore.Http;

MyTenant? tenant = httpContext.GetTenant<MyTenant>();
```

## Tenant-Specific Options

Register options with a factory:

```csharp
builder.WithTenantOptions<TenantSettings>(tenantId => new TenantSettings
{
    Name = tenantId,
    RetryCount = 3
});
```

Or bind options from configuration sections keyed by tenant identifier:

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

Missing or invalid sections throw `InvalidOperationException` with the tenant identifier and validation details.

## Tenant Isolation in Data Providers

`TenantDataOptions` describes tenant storage configuration:

- `SharedDatabase` requires a connection string and uses tenant columns or collection prefixes.
- `DatabasePerTenant` requires a connection string and database name.
- `SchemaPerTenant` requires a connection string and schema name for relational providers.
- `CollectionPrefix` is used by MongoDB shared database isolation.

Entity Framework Core applies tenant query filters, assigns the current tenant on inserts, protects tenant identifiers on updates, and blocks cross-tenant deletes. MongoDB applies tenant filters through `MongoDbSession`, assigns tenant metadata on create, and rejects schema-per-tenant mode with `NotSupportedException`.

Resolve tenant storage per request through `IEntityFrameworkCoreTenantDbContextFactory<TDbContext>` or `IMongoDbTenantSessionFactory`.

## Cross-Flow Metadata

When accessors are registered, the tenant identifier propagates through:

- `StoredEvent.TenantId`.
- `OutboxMessage.TenantId` and `InboxRecord.TenantId`.
- Audit entries and MongoDB audit fields.
- `LoggingScopeEnricher` scope key `tenantId`.
- `Carcass.Http` activity tag `carcass.tenant_id`.
- `Carcass.Data` activity tag `carcass.tenant_id`.

For background processing, restore tenant context with `ITenantScopeFactory<TTenant>.RunAsync` before resolving tenant-scoped services.

## Security Rules

- Resolve tenants from trusted request metadata only.
- Validate that the tenant is active before opening a tenant scope.
- Reject conflicting resolution sources in multi-source applications.
- Never accept a tenant identifier from a command or query body when it can be derived from the request context.
- Do not reuse a tenant-scoped `DbContext` or MongoDB session across tenants.
- Treat missing or invalid tenant context as a client error or configuration error, never as a reason to fall back to a global tenant.
- Keep administrative cross-tenant operations in a separate context and identity path.

