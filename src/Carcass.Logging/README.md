# Carcass.Logging

Typed and non-generic `ILogger` adapters with structured logging redaction, safe contextual scopes, and native dependency injection registration.

## Installation

```bash
dotnet add package Carcass.Logging
```

## Quickstart

```csharp
using Carcass.Logging.Adapters.Abstracts;
using Microsoft.Extensions.DependencyInjection;

services.AddLogging();
services.AddCarcassLoggerAdapterFactory(options =>
{
    options.Enabled = true;
    options.Replacement = "[REDACTED]";
});

ILoggerAdapterFactory adapterFactory = serviceProvider.GetRequiredService<ILoggerAdapterFactory>();
LoggerAdapter<Program> logger = adapterFactory.CreateLoggerAdapter<Program>();
logger.LogInformation("User {User} signed in with {Password}", "bob", "secret");
```

The message and the structured `Password` value are redacted before reaching the underlying logger.

## Dependency Injection

`AddCarcassLoggerAdapterFactory` registers:

- `LoggingRedactionOptions` as a singleton.
- `ILoggerAdapterFactory` as a singleton factory.
- `LoggingScopeEnricher` as a scoped service.

`LoggerAdapterFactory` creates `LoggerAdapter` and `LoggerAdapter<TCategoryName>` instances backed by `RedactingLogger` wrappers.

## Configuration and Options

`LoggingRedactionOptions` controls redaction behavior.

| Option          | Default                 | Purpose                                                                     |
| --------------- | ----------------------- | --------------------------------------------------------------------------- |
| `Enabled`       | `true`                  | Enables or disables redaction.                                              |
| `Replacement`   | `[REDACTED]`            | Replacement text for redacted values.                                       |
| `SensitiveKeys` | Common credential names | Case-insensitive set of structured log property names treated as sensitive. |

Default sensitive keys include `password`, `passwd`, `pwd`, `secret`, `token`, `access_token`, `refresh_token`, `id_token`, `apiKey`, `api_key`, `x-api-key`, `authorization`, `cookie`, `set-cookie`, and `client_secret`.

`SensitiveDataRedactor` also redacts bearer tokens and `key=value` credential patterns embedded in message text.

## Safe Enriched Scopes

`LoggingScopeEnricher` builds a logging scope from only safe contextual identifiers:

- `correlationId` from `ICorrelationIdAccessor`.
- `tenantId` from `ITenantIdAccessor`.
- `userId` from `IUserIdAccessor`.

```csharp
LoggingScopeEnricher enricher = scope.ServiceProvider.GetRequiredService<LoggingScopeEnricher>();
using IDisposable? scope = enricher.BeginScope(logger);
```

The enricher omits missing values and does not include request bodies, tokens, or personal data.

## Limitations

- `Carcass.Logging` provides adapters, redaction, and scope enrichment. It does not provide a log sink or logging provider.
- Configure `Microsoft.Extensions.Logging` providers separately.
- Redaction operates on log messages and structured property values. Never log secrets intentionally, even with redaction enabled.
- Scope enrichment requires registered accessor implementations. Missing accessors produce no corresponding scope key.

## Related Packages

- [Carcass.Core](../Carcass.Core/README.md)
- [Carcass.Http](../Carcass.Http/README.md)
- [Packages and Dependency Injection](../../docs/packages.md)
