# Carcass.Logging

`Carcass.Logging` provides typed and non-generic `ILogger` adapters, structured redaction, and safe logging scope enrichment. It wraps `Microsoft.Extensions.Logging` and does not provide a sink or exporter.

## Install

```bash
dotnet add package Carcass.Logging
```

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

Registered services:

- `LoggingRedactionOptions` singleton.
- `ILoggerAdapterFactory` singleton.
- `LoggingScopeEnricher` scoped.

## Adapters

`ILoggerAdapterFactory` creates:

- `CreateLoggerAdapter<TCategoryName>()`
- `CreateLoggerAdapter(ILogger logger)`
- `CreateLoggerAdapter(string categoryName)`

`LoggerAdapter` and `LoggerAdapter<TCategoryName>` inherit `LoggerAdapterBase`. The base class exposes structured methods for trace through critical levels.

```csharp
using Carcass.Logging.Adapters.Abstracts;

ILoggerAdapterFactory factory = serviceProvider.GetRequiredService<ILoggerAdapterFactory>();
LoggerAdapter<OrderHandler> logger = factory.CreateLoggerAdapter<OrderHandler>();

logger.LogInformation("Order {OrderId} placed for {Amount} {Currency}.", orderId, 42.5m, "USD");
```

`LoggerAdapterFactory` wraps each underlying logger with `RedactingLogger`, so message templates and structured values pass through redaction before reaching the sink.

## Redaction

`LoggingRedactionOptions`:

| Option          | Default          | Purpose                                   |
| --------------- | ---------------- | ----------------------------------------- |
| `Enabled`       | `true`           | Enables redaction                         |
| `Replacement`   | `[REDACTED]`     | Replacement text                          |
| `SensitiveKeys` | Credential names | Case-insensitive sensitive property names |

Default sensitive keys include `password`, `passwd`, `pwd`, `secret`, `token`, `access_token`, `refresh_token`, `id_token`, `apiKey`, `api_key`, `x-api-key`, `authorization`, `cookie`, `set-cookie`, and `client_secret`.

`SensitiveDataRedactor` also handles bearer tokens and `key=value` credential patterns in message text.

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

Redaction is a safety layer. Do not log raw secrets, request bodies, or personal data.

## Scope Enrichment

`LoggingScopeEnricher` creates a scope containing only safe identifiers:

- `traceId` from `Activity.Current.TraceId` when an activity exists.
- `correlationId` from `ICorrelationIdAccessor`.
- `tenantId` from `ITenantIdAccessor`.
- `userId` from `IUserIdAccessor`.

```csharp
using Carcass.Logging.Enrichment;

LoggingScopeEnricher enricher =
    scope.ServiceProvider.GetRequiredService<LoggingScopeEnricher>();
using IDisposable? logScope = enricher.BeginScope(logger);
```

Missing values are omitted. The enricher never copies request bodies, tokens, or personal data.

## HTTP and Background Flow

```mermaid
sequenceDiagram
    participant HTTP as HTTP pipeline
    participant Correlation as Accessor
    participant Activity as Activity
    participant Enricher as LoggingScopeEnricher
    participant Sink as Logger

    HTTP->>Correlation: Set correlation identifier
    HTTP->>Activity: Start or enrich request activity
    Enricher->>Activity: Read traceId
    Enricher->>Correlation: Read correlationId
    Enricher->>Sink: BeginScope with safe identifiers
```

For background work, create a DI scope per job, restore tenant context, and begin the log scope before processing messages. Do not store a scoped enricher or accessor in a singleton worker.

## Limitations

- No log sink, exporter, or provider is included.
- Redaction applies to messages and structured values; it does not secure an application that logs secrets by design.
- Accessor values are absent when no accessor is registered or no ambient scope exists.
- `traceId` is present only when an `Activity` is active.
- Scope keys are stable API names; renaming them breaks log queries and dashboards.

## Security and Review Checklist

- Confirm no secrets or personal data are logged before relying on redaction.
- Extend `SensitiveKeys` for application-specific sensitive fields.
- Keep logs structured with message templates.
- Ensure scope values contain identifiers only.
- Verify redaction tests for both message templates and embedded credentials.
- Review log output for tenant and correlation identifiers in multi-tenant flows.

