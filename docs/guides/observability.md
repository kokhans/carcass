# Observability

Carcass standardizes three signals: traces through `ActivitySource`, metrics through `Meter`, and health through `IHealthCheck`. Logging scope enrichment adds safe contextual identifiers without payloads or secrets.

## Telemetry Names

| Source            | Kind             | Name              | Owner               |
| ----------------- | ---------------- | ----------------- | ------------------- |
| `Carcass.Http`    | `ActivitySource` | `Carcass.Http`    | `Carcass.Http`      |
| `Carcass.Http`    | `Meter`          | `Carcass.Http`    | `Carcass.Http`      |
| `Carcass.Data`    | `ActivitySource` | `Carcass.Data`    | `Carcass.Data.Core` |
| `Carcass.Data`    | `Meter`          | `Carcass.Data`    | `Carcass.Data.Core` |
| `Carcass.SignalR` | `Meter`          | `Carcass.SignalR` | `Carcass.SignalR`   |

Use the published constants in code. Do not hard-code names or tag keys in application instrumentation.

## HTTP Telemetry

`HttpTelemetryMiddleware` starts or reuses an activity and records request counters and duration when `EnableTelemetry` is true. When an upstream activity already exists, the middleware enriches it instead of creating a nested request span.

Tags:

- `http.request.method`
- `url.path`
- `url.scheme`
- `http.response.status_code`
- `carcass.correlation_id`
- `carcass.tenant_id`
- `carcass.user_id`

Instruments:

- `carcass.http.requests` counter.
- `carcass.http.request.duration` histogram in milliseconds.

```csharp
using Carcass.Http.Telemetry;

string sourceName = CarcassHttpTelemetry.ActivitySourceName;
string methodTag = CarcassHttpTelemetry.HttpRequestMethod;
```

## Data Telemetry

`CarcassDataTelemetry` defines the shared data source and meter.

Activities:

- `event-store.append`
- `outbox.process-batch`
- `outbox.handle`

Metrics:

- `carcass.data.event.append.duration`
- `carcass.data.events.appended`
- `carcass.data.events.append.failures`
- `carcass.data.outbox.handler.duration`
- `carcass.data.outbox.processed`
- `carcass.data.outbox.failed`
- `carcass.data.outbox.retries`
- `carcass.data.outbox.dead_lettered`
- `carcass.data.outbox.backlog`
- `carcass.data.inbox.processed`
- `carcass.data.inbox.duplicates`

Tags:

- `carcass.aggregate_type`
- `carcass.event_type`
- `carcass.outbox_type`
- `carcass.outcome`
- `carcass.tenant_id`
- `carcass.correlation_id`

## End-to-End Trace Flow

```mermaid
sequenceDiagram
    participant HTTP as Carcass.Http
    participant Handler as Command handler
    participant Repo as EventSourcedAggregateRepository
    participant Outbox as OutboxProcessor
    participant Store as Event/outbox stores

    HTTP->>HTTP: Request span
    HTTP->>Handler: Execute command
    Handler->>Repo: Save aggregate
    Repo->>Store: Append events
    Repo-->>HTTP: event-store.append span + metrics
    Handler->>Outbox: Enqueue outbox message
    Outbox->>Store: Pending batch
    Outbox-->>HTTP: outbox.process-batch span
    Outbox->>Outbox: outbox.handle span + handler duration
    Outbox->>Store: Mark processed or failed
```

The HTTP request, event append, outbox batch, and handler spans share the current `Activity` trace when the application configures a trace exporter. If no exporter is installed, activities still flow through `Activity.Current` and enrich logs.

## Health Checks

### Outbox Health

`OutboxHealthCheck` reads pending messages up to the failure threshold and reports:

- `Healthy` below the warning threshold.
- `Degraded` at or above the warning threshold.
- `Unhealthy` at or above the failure threshold.
- `Unhealthy` when the outbox store throws.

Defaults are 100 pending messages for degraded and 1000 pending messages for unhealthy.

```csharp
using Carcass.Data.Core.HealthChecks;
using Microsoft.Extensions.DependencyInjection;

services.AddHealthChecks()
    .AddCheck<OutboxHealthCheck>("outbox");
```

### Storage Health

- `EntityFrameworkCoreStorageHealthCheck<TDbContext>` calls `CanConnectAsync`.
- `MongoDbStorageHealthCheck` runs a MongoDB `ping` command.

Both checks return `Healthy` or `Unhealthy` with cancellation support.

```csharp
using Carcass.Data.MongoDb.HealthChecks;
using Microsoft.Extensions.DependencyInjection;

services.AddHealthChecks()
    .AddCheck<MongoDbStorageHealthCheck>("mongodb");
```

Map the health endpoint with `MapCarcassHealthChecks()` after `UseCarcassHttp()`.

## Logging Correlation

`LoggingScopeEnricher` adds only safe identifiers:

- `traceId` from `Activity.Current.TraceId`.
- `correlationId` from `ICorrelationIdAccessor`.
- `tenantId` from `ITenantIdAccessor`.
- `userId` from `IUserIdAccessor`.

```csharp
using Carcass.Logging.Enrichment;
using Microsoft.Extensions.Logging;

LoggingScopeEnricher enricher = scope.ServiceProvider.GetRequiredService<LoggingScopeEnricher>();
using IDisposable? logScope = enricher.BeginScope(logger);
```

Missing values are omitted. The enricher never adds request bodies, tokens, or personal data.

## Instrumentation Checklist

- Name meters and sources from the published constants.
- Add tags with low-cardinality values. Do not put aggregate identifiers, correlation identifiers, or payloads in metric tags.
- Use `TimeProvider` for business timestamps so tests and traces stay deterministic.
- Keep activity names stable; dashboards and alerts depend on them.
- Record expected failures with counters and statuses instead of throwing inside instrumentation.
- Avoid emitting high-cardinality metric tags from tenant or user identifiers in production unless the metrics backend supports bounded cardinality.
- Verify health checks report `Degraded` and `Unhealthy` paths in tests.

