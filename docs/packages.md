# Packages and Dependency Injection

Carcass packages are designed to be composed through `Microsoft.Extensions.DependencyInjection`.
All DI extension methods live in the `Microsoft.Extensions.DependencyInjection` namespace.

## Package map

| Package | Purpose | Primary registrations |
| --- | --- | --- |
| `Carcass.Core` | Shared abstractions, accessors, `Result<T>`, helpers, and extensions | `AddCarcassNullableUserIdAccessor`, `AddCarcassNullableCorrelationIdAccessor`, `AddCarcassNullableTenantIdAccessor`, `AddCarcassDependencyStore<T>`, `AddCarcassDependencyResolver<T>` |
| `Carcass.Http` | ASP.NET Core HTTP identity and CORS helpers | `AddCarcassHttpUserIdentityProvider`, `AddCarcassHttpUserIdAccessor`, `AddCarcassCors` |
| `Carcass.Logging` | `ILogger` adapter factory | `AddCarcassLoggerAdapterFactory` |
| `Carcass.Metadata` | Validated, tenant-aware in-memory metadata and ad-hoc metadata | `AddCarcassInMemoryMetadataStore`, `AddCarcassAdHocMetadataAccessor` |
| `Carcass.Multitenancy.Core` | Tenant resolution middleware, stores, and strategies | `AddCarcassMultitenancy<TTenant>`, `AddCarcassInMemoryTenantStore<TTenant>`, `AddCarcassTenantProvider<TTenant>` |
| `Carcass.Json.Core` / `Carcass.Json.SystemTextJson` | JSON provider abstraction and System.Text.Json implementation | `AddCarcassSystemTextJsonProvider` |
| `Carcass.Yaml.Core` / `Carcass.Yaml.YamlDotNet` | YAML provider abstraction and YamlDotNet implementation | `AddCarcassYamlDotNetProvider` |
| `Carcass.Data.Core` | Data sessions, auditing, DDD/CQRS/event-sourcing abstractions | Package-specific session registrations |
| `Carcass.Data.EntityFrameworkCore` | EF Core sessions, audit interceptor, model builder helpers | `AddCarcassEntityFrameworkCoreSession<TDbContext>`, `optionsBuilder.UseCarcassAudit()` |
| `Carcass.Data.MongoDb` | MongoDB sessions, checkpoint and snapshot repositories | `AddCarcassMongoDb`, `AddCarcassMongoDbSession`, `AddCarcassMongoDbCheckpointRepository`, `AddCarcassMongoDbSnapshotRepository` |
| `Carcass.SignalR` | Hub publishers and message dispatcher | `AddCarcassSignalRPublisher<TPublisher>`, `AddCarcassSignalRMessageDispatcher` |
| `Carcass.Swashbuckle` | Swagger generation and schema exclusion filter | `AddCarcassSwashbuckle` |

## Quickstarts

### Core accessors and results

```csharp
using Carcass.Core;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassNullableUserIdAccessor();
services.AddCarcassNullableCorrelationIdAccessor();
services.AddCarcassNullableTenantIdAccessor();

Result<int> parsed = Result<int>.Fail(failureReason: "Invalid input.");
Result<string> mapped = parsed.Map(value => value.ToString());
```

### HTTP identity and CORS

```csharp
using Carcass.Http.Settings;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttpUserIdentityProvider(new HttpUserIdentityProviderSettings("sub"));
services.AddCarcassHttpUserIdAccessor();
services.AddCarcassCors(new Carcass.Http.Options.CorsOptions
{
    AllowedOrigins = ["https://app.example.com"]
});
```

### Multitenancy

```csharp
using Carcass.Multitenancy.Core.ResolutionStrategies;
using Carcass.Multitenancy.Core.Stores;
using Microsoft.Extensions.DependencyInjection;

services
    .AddCarcassMultitenancy<MyTenant>()
    .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
    .WithTenantResolutionStrategy<ClaimTenantResolutionStrategy>()
    .WithTenantStore<InMemoryTenantStore<MyTenant>>();
```

Register `TenantMiddleware<MyTenant>` in the ASP.NET Core pipeline. The resolved tenant is stored in the request feature `TenantFeature<TTenant>` and accessed through `HttpContext.GetTenant<TTenant>()`.

### Metadata

```csharp
using Carcass.Metadata.Options;
using Carcass.Metadata.Stores;
using Carcass.Metadata.Validation;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassInMemoryMetadataStore();
services.AddCarcassAdHocMetadataAccessor();

// Optional explicit validator with custom limits:
services.AddSingleton<IMetadataValidator>(new MetadataValidator(new MetadataValidationOptions
{
    MaxKeyLength = 128,
    MaxStringValueLength = 4096
}));
```

When an `ITenantIdAccessor` is registered, metadata keys are automatically scoped to the current tenant.

### JSON and YAML providers

```csharp
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassSystemTextJsonProvider(new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true
});
services.AddCarcassYamlDotNetProvider();

// Providers expose TryDeserialize, Deserialize, Serialize, and async stream overloads.
```

### Entity Framework Core sessions and auditing

```csharp
using Carcass.Data.EntityFrameworkCore.Extensions;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassEntityFrameworkCoreSession<MyDbContext>();

var options = new DbContextOptionsBuilder<MyDbContext>()
    .UseSqlite(connectionString)
    .UseCarcassAudit(useAuditEntry: true, JsonColumnType.Jsonb)
    .Options;
```

`AuditInterceptor` handles synchronous and asynchronous `SaveChanges`, soft deletes, composite keys, and old/new value snapshots.

### MongoDB sessions

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassMongoDb(configuration);
services.AddCarcassMongoDbSession();
services.AddCarcassMongoDbCheckpointRepository();
services.AddCarcassMongoDbSnapshotRepository();
```

`MongoDbSession` defaults to `Scoped` lifetime, passes active transactions to every operation, applies soft-delete filtering, and supports both `string` and `ObjectId` identifiers.

### SignalR

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassSignalRPublisher<MyHubPublisher>();
services.AddCarcassSignalRMessageDispatcher();
```

### Swagger / Swashbuckle

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassSwashbuckle(configuration);

// Configuration section:
// {
//   "Carcass": {
//     "Swashbuckle": {
//       "Name": "My API",
//       "Version": "v1"
//     }
//   }
// }
```
