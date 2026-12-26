# Carcass.Core

`Carcass.Core` contains shared core abstractions: ambient accessors, `Result<T>`, `DomainException`, serialization contracts and converters, dependency injection registrations, safe helper classes, and retained extension methods.

## Install

```bash
dotnet add package Carcass.Core
```

The package has no reference to ASP.NET Core, Entity Framework Core, MongoDB, or another Carcass package.

## Registration

```csharp
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassNullableUserIdAccessor();
services.AddCarcassNullableCorrelationIdAccessor();
services.AddCarcassNullableTenantIdAccessor();
services.AddCarcassSystemTextJsonProvider(new JsonSerializerOptions(JsonSerializerDefaults.Web));
services.AddCarcassDependencyStore(new DependencyStore<Type>());
services.AddCarcassDependencyResolver<Type>();
```

| Registration                              | Lifetime      | Contract                                            |
| ----------------------------------------- | ------------- | --------------------------------------------------- |
| `AddCarcassNullableUserIdAccessor`        | Scoped        | `IUserIdAccessor`                                   |
| `AddCarcassNullableCorrelationIdAccessor` | Scoped        | `ICorrelationIdAccessor`                            |
| `AddCarcassNullableTenantIdAccessor`      | Scoped        | `ITenantIdAccessor`                                 |
| `AddCarcassSystemTextJsonProvider`        | Singleton     | `ISerializationProvider`, `ISystemTextJsonProvider` |
| `AddCarcassDependencyStore<T>`            | Singleton     | `DependencyStore<T>`                                |
| `AddCarcassDependencyResolver<T>`         | Singleton     | `DependencyResolver<T>`                             |
| `AddCarcassServiceProviderLocator`        | Static setter | `ServiceProviderLocator`                            |

## Ambient Accessors

Accessors expose optional request or background context without passing values through every method signature.

```csharp
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;

string? correlationId = correlationIdAccessor.TryGetCorrelationId();
string? tenantId = tenantIdAccessor.TryGetTenantId();
string? userId = userIdAccessor.TryGetUserId();
```

`Carcass.Core` provides nullable implementations. `Carcass.Http` and `Carcass.Multitenancy.Core` replace or extend them with request-aware and tenant-aware accessors. Accessor behavior is covered by the accessor extension helpers:

- `CorrelationIdAccessorExtensions`
- `TenantIdAccessorExtensions`
- `UserIdAccessorExtensions`

Keep accessors out of static state in application code. Resolve them from a scope or pass them explicitly to background operations.

## Result<T>

`Result<T>` represents an expected, recoverable outcome.

- `Result<T>.Success(payload)`
- `Result<T>.Fail(failureException, failureReason, failureType, failureData)`
- `IsSuccess`, `Payload`, `FailureReason`, `FailureException`, `FailureData`
- `Map`, `Bind`, `Match`
- Non-generic `Result.Success()` and `Result.Fail(...)`

`ResultExecutor.ExecuteAsync` captures non-cancellation exceptions and propagates `OperationCanceledException`.

```csharp
using Carcass.Core;

Result<string> loaded = await ResultExecutor.ExecuteAsync(
    cancellationToken => LoadAsync(cancellationToken),
    cancellationToken
);

string message = loaded.Match(
    value => value ?? "empty",
    failure => failure.FailureReason ?? "failed"
);
```

See `docs/guides/result-usage.md` for boundaries and HTTP mapping.

## Domain Failures

`DomainException` carries:

- A caller-safe `Message`.
- A stable `Code`.
- A `DomainFailureKind`: `Validation`, `RuleViolation`, `NotFound`, `Conflict`, or `Forbidden`.
- Optional validation `Errors` keyed by member name.

```csharp
using Carcass.Core.Exceptions;

throw new DomainException(
    "Only a placed order can be completed.",
    "orders.invalid-state",
    DomainFailureKind.Conflict
);
```

`Carcass.Http` maps these kinds to HTTP status codes and ProblemDetails extensions. Use `DomainException` for predictable domain rule failures; keep argument guard exceptions and unexpected infrastructure exceptions separate.

## Notifications

`Carcass.Core.Notifications` defines:

- `INotification`: marker for notification messages.
- `INotificationHandler<TNotification>`: asynchronous handler contract with `HandleAsync(TNotification, CancellationToken)`.

```csharp
using Carcass.Core.Notifications;

public sealed record OrderShipped(Guid OrderId) : INotification;

public sealed class NotifyCustomerHandler : INotificationHandler<OrderShipped>
{
    public Task HandleAsync(OrderShipped notification, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
```

Carcass does not provide a notification dispatcher or mediator. Applications invoke handlers explicitly or through their own composition.

## Serialization

`ISerializationProvider` exposes synchronous and asynchronous serialization methods and `TryDeserialize` overloads. `ISystemTextJsonProvider` adds the System.Text.Json-specific contract. `SystemTextJsonProvider` implements both with:

- `JsonSerializerOptions` supplied at construction.
- Generic and `Type` overloads.
- Real `TryDeserialize` failure semantics.
- Value-type support.
- `DateOnlyJsonConverter`, `TimeOnlyJsonConverter`, `ShortGuidJsonConverter`, and `ResultFailureDataJsonConverter`.

```csharp
using System.Text.Json;
using Carcass.Core.Abstracts;
using Carcass.Core.Json.Providers;

ISerializationProvider serializer = new SystemTextJsonProvider(new JsonSerializerOptions());
string json = serializer.Serialize(new {Name = "Carcass"});
bool ok = serializer.TryDeserialize<MyPayload>(json, out MyPayload? payload);
```

### Trimming and AOT

Generic and `Type` reflection overloads on `ISerializationProvider` and `SystemTextJsonProvider` are annotated `[RequiresUnreferencedCode]` and `[RequiresDynamicCode]`. For trimmed or Native AOT applications, use `JsonSerializerContext` type information directly in event registration delegates or custom serialization boundaries.

`SystemTextJsonSettings` builds reusable default options. `AddCarcassSystemTextJsonProvider` creates one singleton provider instance for both interfaces.

## Dependency Store and Service Locator

`DependencyStore<TDependency>` stores keyed dependencies with required and optional lookup. `DependencyResolver<TDependency>` resolves a dependency by name from the store. These types are used by infrastructure registrations and are available for application registries.

`ServiceProviderLocator` is a compatibility fallback for frameworks that create objects outside DI.

```csharp
using Carcass.Core.Locators;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassServiceProviderLocator(app.Services);

MyService service = ServiceProviderLocator.Current.GetRequiredService<MyService>();
MyService? optional = ServiceProviderLocator.CurrentOrNull?.GetOptionalService<MyService>();
```

Prefer constructor injection. Use `ServiceProviderLocator` only when a non-injectable framework API requires it. Call `ServiceProviderLocator.Reset()` in test cleanup. The locator does not own or dispose the provider.

## Helpers

- `ArgumentVerifier`: argument null, default, and requirement checks.
- `Disposable`: reusable dispose pattern base.
- `ShortGuid`: compact Guid text representation with `JsonConverter`.
- `ShortCode`: short code generation.
- `SlugHelper`: slug generation.
- `UrlHelper`: URL composition and query string helpers.
- `AsyncHelper`: safe async invocation helpers.
- `EnumHelper`: enum metadata helpers.
- `HashCodeHelper`: hash code composition.
- `FileHelper`: file helpers.
- `ExecutionHelper`: execution timing and exception helpers.
- `AssemblyHelper`: assembly metadata helpers.
- `Nothing`: value-free result placeholder.
- `DependencyDescriptorAttribute`: dependency metadata attribute.
- `NotNullException` and `NullException`: argument checks.

## Extensions

`Carcass.Core.Extensions` contains 379 retained extension methods in 35 non-partial static classes. The repository audit in `docs/reference/extensions-audit.md` lists all 464 reviewed declarations, removed duplicates, and platform replacements.

Categories:

- **Strings:** casing, comparison, search, extraction, truncation, masking, validation, parsing, Base64, hashing, and character cleanup.
- **Enumerables and collections:** filtering, partitioning, paging, slicing, shuffling, searching, aggregation, conversion, and range operations.
- **Dictionaries:** required lookups, factories, counters, merging, comparison, inversion, and key removal.
- **Dates and times:** day, week, month, quarter, year, business day, age, Unix time, overlap, and boundary helpers for `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, and `TimeSpan`.
- **Numbers and statistics:** parity, squares, rounding, file sizes, percentages, products, medians, variance, standard deviation, and percentiles.
- **Objects and reflection:** null handling, delegate safety, attribute access, property access, assembly inspection, and type classification.
- **Binary and text utilities:** byte arrays, streams, `StringBuilder`, `Char`, `Boolean`, `Guid`, URI, and query string helpers.
- **Tasks and exceptions:** result tapping, mapping, binding, cancellation handling, task aggregation, exception chains, and log formatting.
- **HTTP status codes:** status code classification helpers.

Use platform APIs when a direct replacement exists in .NET 11 or referenced Microsoft.Extensions packages. The audit records every removal.

## Failure and Compatibility Notes

- Reflection serialization is not trimming or AOT compatible.
- `SystemTextJsonProvider` requires non-null `JsonSerializerOptions`.
- `Result<T>` is not a universal return type.
- `ServiceProviderLocator` is a fallback, not the primary dependency resolution mechanism.
- Extension methods are retained only when they add semantics or null contracts beyond platform APIs.

