# Carcass.Core

Core abstractions, accessors, result types, JSON serialization, helpers, and native dependency injection registrations shared by all Carcass packages.

## Installation

```bash
dotnet add package Carcass.Core
```

## Quickstart

```csharp
using Carcass.Core;

Result<int> parsed = Result<int>.Success(42);
Result<string> mapped = parsed.Map(value => value.ToString());
Result<int> failed = Result<int>.Fail(failureReason: "Invalid input.");
```

`Result<T>` avoids exception-driven flow for expected failures. Use `ResultExecutor.ExecuteAsync` to convert exceptions into failed results at a boundary.

```csharp
using Carcass.Core;

Result<string> result = await ResultExecutor.ExecuteAsync(
    cancellationToken => LoadValueAsync(cancellationToken),
    cancellationToken
);
```

## Dependency Injection

All registrations live in the `Microsoft.Extensions.DependencyInjection` namespace.

```csharp
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassNullableUserIdAccessor();
services.AddCarcassNullableCorrelationIdAccessor();
services.AddCarcassNullableTenantIdAccessor();
services.AddCarcassDependencyStore<MyDependency>();
services.AddCarcassSystemTextJsonProvider(new JsonSerializerOptions(JsonSerializerDefaults.Web));
```

- `AddCarcassNullableUserIdAccessor` registers the scoped nullable user identifier accessor.
- `AddCarcassNullableCorrelationIdAccessor` registers the scoped nullable correlation identifier accessor.
- `AddCarcassNullableTenantIdAccessor` registers the scoped nullable tenant identifier accessor.
- `AddCarcassSystemTextJsonProvider` registers `ISerializationProvider` and `ISystemTextJsonProvider`.

## Serialization

`ISerializationProvider` is the Carcass serialization contract. `SystemTextJsonProvider` implements it with System.Text.Json, synchronous and asynchronous stream APIs, real `TryDeserialize` semantics, value-type support, and invariant-culture `DateOnly` and `TimeOnly` converters.

```csharp
using Carcass.Core.Abstracts;
using Carcass.Core.Json.Providers;

ISerializationProvider serializer = new SystemTextJsonProvider();
string json = serializer.Serialize(new {Name = "Carcass"});
bool parsedOk = serializer.TryDeserialize<MyPayload>(json, out MyPayload? payload);
```

## Service Locator Fallback

Prefer constructor injection for all application and library code. Use `ServiceProviderLocator` only when a framework or third-party API creates an object outside dependency injection and cannot provide the required service through its constructor.

```csharp
using Carcass.Core.Locators;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassServiceProviderLocator(app.Services);

MyService service = ServiceProviderLocator.Current.GetRequiredService<MyService>();
```

```csharp
using Carcass.Core.Locators;

MyService? optional = ServiceProviderLocator.CurrentOrNull?.GetOptionalService<MyService>();
```

Use `ServiceProviderLocator.Reset()` in test cleanup when replacing the static provider. The locator does not own or dispose the provider.

## Utilities

`Carcass.Core` also provides `ArgumentVerifier`, `Disposable`, `ShortGuid`, `ShortCode`, `SlugHelper`, `UrlHelper`, `AsyncHelper`, and `HashCodeHelper`.

## Extensions

`Carcass.Core.Extensions` contains more than 460 extension methods in 35 non-partial static classes and uses only .NET APIs. Each class lives in its own file.

- **Strings:** case conversion, comparison, search, extraction, truncation, masking, validation, parsing, Base64, SHA-256 hashing, and character cleanup.
- **Enumerables and collections:** filtering, partitioning, paging, slicing, shuffling, searching, aggregation, conversion, range operations, queues, stacks, and observable collections.
- **Dictionaries:** required lookups, factories, counters, merging, comparison, inversion, and key removal.
- **Dates and times:** day, week, month, quarter, year, business day, age, Unix time, range overlap, and boundary helpers for `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, and `TimeSpan`.
- **Numbers and statistics:** sign checks, parity, squares, rounding, file sizes, percentages, products, medians, variance, standard deviation, and percentiles.
- **Objects and reflection:** null handling, fluent actions, safe delegates, attribute access, property access, assembly inspection, and type classification.
- **Binary and text utilities:** byte arrays, streams, `StringBuilder`, characters, Booleans, GUIDs, URIs, and query string manipulation.
- **Tasks and exceptions:** result tapping, mapping, binding, cancellation handling, task aggregation, exception chains, and log formatting.
- **HTTP status codes:** success, client error, and server error classification.

## Configuration

- `SystemTextJsonSettings` controls JSON options passed to `SystemTextJsonProvider`.
- Accessor registration is scoped where the accessor depends on request state.
- `AddCarcassDependencyStore<TDependency>` registers a scoped dependency store for keyed lookups inside a scope.

## Limitations

- `Carcass.Core` has no ASP.NET Core, Entity Framework Core, MongoDB, or Autofac dependency.
- Prefer constructor injection. `ServiceProviderLocator` is an optional fallback for non-injectable framework scenarios and is not recommended as the primary resolution mechanism.
- Only System.Text.Json is implemented in this package.

## Related Packages

- [Carcass.Multitenancy.Core](../Multitenancy/Carcass.Multitenancy.Core/README.md)
- [Carcass.Data.Core](../Data/Carcass.Data.Core/README.md)
- [Getting Started](../../docs/getting-started.md)
- [Packages and Dependency Injection](../../docs/packages.md)
