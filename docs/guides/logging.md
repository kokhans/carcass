# Logging

`Carcass.Logging` provides typed and non-generic `ILogger` adapters, structured redaction, and safe logging scope enrichment. It wraps the standard `Microsoft.Extensions.Logging` infrastructure and does not provide a log sink.

## Registration

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddLogging();
services.AddCarcassLoggerAdapterFactory(options =>
{
    options.Enabled = true;
    options.Replacement = "[REDACTED]";
    options.SensitiveKeys.Add("accountNumber");
});
```

`AddCarcassLoggerAdapterFactory` registers:

- `LoggingRedactionOptions` as a singleton.
- `ILoggerAdapterFactory` as a singleton factory.
- `LoggingScopeEnricher` as a scoped service.

## Adapters

`ILoggerAdapterFactory` creates adapters for a category type, a category name, or an existing `ILogger`.

```csharp
using Carcass.Logging.Adapters.Abstracts;
using Microsoft.Extensions.Logging;

ILoggerAdapterFactory factory = serviceProvider.GetRequiredService<ILoggerAdapterFactory>();
LoggerAdapter<OrderHandler> typedLogger = factory.CreateLoggerAdapter<OrderHandler>();
LoggerAdapter nonGenericLogger = factory.CreateLoggerAdapter("Orders");

typedLogger.LogInformation("Order {OrderId} placed for {Amount} {Currency}.",
    orderId,
    42.5m,
    "USD"
);
```

`LoggerAdapter` and `LoggerAdapter<TCategoryName>` inherit `LoggerAdapterBase` and provide log methods for trace through critical levels with structured message templates. Prefer message templates over string concatenation so structured logging providers can index values.

## Redaction

`RedactingLogger` inspects the message template, structured property names, and message text.

Default sensitive keys include:

- `password`, `passwd`, `pwd`
- `secret`
- `token`, `access_token`, `refresh_token`, `id_token`
- `apiKey`, `api_key`, `x-api-key`
- `authorization`
- `cookie`, `set-cookie`
- `client_secret`

`SensitiveDataRedactor` also redacts bearer tokens and `key=value` credential patterns embedded in message text.

```csharp
using Carcass.Logging.Options;

services.AddCarcassLoggerAdapterFactory(options =>
{
    options.SensitiveKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "password",
        "token",
        "authorization",
        "paymentCard"
    };
    options.Replacement = "***";
});
```

Redaction is a safety layer, not permission to log secrets. Avoid logging raw request bodies, credentials, tokens, and personal data.

## Scope Enrichment

`LoggingScopeEnricher` builds a scope dictionary from safe identifiers:

```csharp
using Carcass.Logging.Enrichment;

LoggingScopeEnricher enricher =
    scope.ServiceProvider.GetRequiredService<LoggingScopeEnricher>();
using IDisposable? logScope = enricher.BeginScope(logger);

logger.LogInformation("Processing order.");
```

The scope contains:

- `traceId` when `Activity.Current` has a non-default trace identifier.
- `correlationId` when `ICorrelationIdAccessor` returns a value.
- `tenantId` when `ITenantIdAccessor` returns a value.
- `userId` when `IUserIdAccessor` returns a value.

Only safe identifiers are included. The enricher does not inspect or copy the current HTTP context or request body.

## HTTP and Background Correlation

In an HTTP request:

1. `CorrelationIdMiddleware` assigns a correlation identifier.
2. `HttpTelemetryMiddleware` starts or enriches an activity.
3. Accessors resolve correlation, tenant, and user identifiers.
4. `LoggingScopeEnricher` adds those values to log scopes.

In a background worker:

1. Create a new DI scope.
2. Restore tenant context with `ITenantScopeFactory<TTenant>.RunAsync`.
3. Create a correlation scope or set a correlation accessor value when producing outbox or integration logs.
4. Resolve the enricher and begin the log scope.

```csharp
using Carcass.Multitenancy.Core.Scopes.Abstracts;

await tenantScopeFactory.RunAsync(tenant, async () =>
{
    using IServiceScope scope = scopeFactory.CreateScope();
    LoggingScopeEnricher enricher =
        scope.ServiceProvider.GetRequiredService<LoggingScopeEnricher>();
    ILogger logger = scope.ServiceProvider.GetRequiredService<ILogger<OrderWorker>>();
    using IDisposable? logScope = enricher.BeginScope(logger);
    await ProcessAsync(scope.ServiceProvider);
});
```

## Configuration

| Option          | Default                 | Purpose                                   |
| --------------- | ----------------------- | ----------------------------------------- |
| `Enabled`       | `true`                  | Enables redaction                         |
| `Replacement`   | `[REDACTED]`            | Replacement text for sensitive values     |
| `SensitiveKeys` | Common credential names | Case-insensitive sensitive property names |

## Rules and Limitations

- Carcass.Logging does not provide a log sink or exporter. Configure `Microsoft.Extensions.Logging` providers separately.
- Do not log full request or response bodies, tokens, passwords, connection strings, or personal data.
- Treat telemetry property names as an API. Renaming a property breaks dashboards and queries.
- Keep scope values bounded. Do not add unbounded user input to log scopes.
- Redaction preserves the log structure but does not make unsafe logging safe. Review log statements before adding sensitive inputs.

