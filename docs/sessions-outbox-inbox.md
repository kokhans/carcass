# Sessions, Transactions, Outbox, and Inbox

Carcass keeps transaction boundaries, outbox delivery, and inbox idempotency explicit. Providers implement the persistence contracts; the application owns transaction scope, processing loops, retries, and handlers.

## Explicit Session Boundaries

`ITransactionalSession<TTransactionId>` exposes `TransactionId`, `HasActiveTransaction`, `BeginTransactionAsync`, `CommitTransactionAsync`, and `RollbackTransactionAsync`. `TransactionalSessionExtensions.ExecuteInTransactionAsync` begins a transaction, runs an operation, commits on success, rolls back on failure, and preserves the original operation exception when rollback also fails.

```csharp
using Carcass.Data.Core.Sessions.Extensions;
using Carcass.Data.EntityFrameworkCore.Sessions.Abstracts;

await session.ExecuteInTransactionAsync(
    async cancellationToken =>
    {
        await orderRepository.SaveAggregateAsync(order, cancellationToken);
        await outboxStore.AddAsync(message, cancellationToken);
    },
    cancellationToken
);
```

`IEntityFrameworkCoreSession` extends the relational session contract with `SaveChangesAsync` and entity operations. `IMongoDbSession` exposes document operations and forwards the active MongoDB transaction to every operation.

## Atomic Event and Outbox Writes

Use one scoped `DbContext` or MongoDB session for both stores. The Entity Framework Core provider writes event records and outbox records through the same `DbContext` and transaction. The MongoDB provider requires a replica set or sharded cluster for multi-document transactions.

Success path:

1. Resolve `IAggregateRepository`, `IOutboxStore`, and `IEntityFrameworkCoreSession` from one request or worker scope.
2. Begin the transaction through `ExecuteInTransactionAsync`.
3. Save aggregate events through the repository.
4. Add the outbox message with a stable type, payload, optional idempotency key, and optional metadata.
5. Commit the transaction.
6. Return the handler outcome.

Failure path:

1. An event append conflict or outbox write failure throws inside the transaction operation.
2. `ExecuteInTransactionAsync` rolls back the transaction.
3. Neither the event records nor the outbox message become visible.
4. The original exception reaches the caller or middleware.

The sample `PlaceOrderHandler` performs this flow and the sample persistence test verifies that a committed transaction persists both records.

## Outbox Processing

`OutboxProcessor.ProcessBatchAsync` reads pending messages, invokes a handler for each message, marks successful messages as processed, and schedules retries for handler failures. Failed messages record the last error, increment `Attempts`, and receive `NextAttemptAt` using the configured retry delay. `TimeProvider` controls all timestamps.

```csharp
using Carcass.Data.Core.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public sealed class OutboxWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            using IServiceScope scope = scopeFactory.CreateScope();
            OutboxProcessor processor = new(
                scope.ServiceProvider.GetRequiredService<IOutboxStore>(),
                timeProvider
            );
            await processor.ProcessBatchAsync(
                32,
                HandleAsync,
                retryDelay: TimeSpan.FromSeconds(30),
                cancellationToken: stoppingToken
            );
        }
    }

    private static Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
```

The sample application registers `OutboxWorker` as a hosted service and maps `POST /outbox/process` for manual processing. The success path marks the message processed. The failure path retries the message after `NextAttemptAt` and increments attempts and failure metrics.

## Inbox Idempotency

`IInboxStore` tracks message identifiers with `TryBeginProcessingAsync`, `MarkProcessedAsync`, and `MarkFailedAsync`. A duplicate `TryBeginProcessingAsync` returns `false` and increments the inbox duplicate metric without running the business handler.

```csharp
using Carcass.Data.Core.Inbox.Abstracts;

if (!await inboxStore.TryBeginProcessingAsync(message.Id, tenantId, cancellationToken))
    return;

try
{
    await businessHandler.HandleAsync(message, cancellationToken);
    await inboxStore.MarkProcessedAsync(message.Id, cancellationToken);
}
catch
{
    await inboxStore.MarkFailedAsync(message.Id, cancellationToken);
    throw;
}
```

The failure path releases the in-progress marker so a later delivery can retry. The success path records the message identifier so duplicate delivery runs once.

## Provider Behavior

- Entity Framework Core stores outbox and inbox records in `carcass_outbox` and `carcass_inbox` tables configured by `ApplyCarcassDataModel`. The outbox table has a unique idempotency key index and a processing index for `(ProcessedAt, NextAttemptAt)`.
- MongoDB stores outbox and inbox documents in `carcass_outbox` and `carcass_inbox` collections. Transactional outbox writes require a MongoDB session transaction.
- In-memory outbox and inbox stores are thread-safe and process-local. They are intended for development, tests, and single-process scenarios and are not durable across restarts.
- Duplicate outbox message identifiers and duplicate idempotency keys are treated idempotently by Entity Framework Core; MongoDB outbox writes check duplicates before insert.

## Health Checks

`OutboxHealthCheck` reports `Healthy`, `Degraded`, or `Unhealthy` from the pending backlog and store reachability. Default thresholds are `100` pending messages for degraded and `1000` pending messages for unhealthy. Override thresholds in the constructor when registering the check.

```csharp
using Carcass.Data.Core.HealthChecks;
using Carcass.Data.EntityFrameworkCore.HealthChecks;

services.AddHealthChecks()
    .AddCheck<OutboxHealthCheck>("outbox")
    .AddCheck<EntityFrameworkCoreStorageHealthCheck<OrdersDbContext>>("storage");
```

Entity Framework Core storage health checks call `CanConnectAsync`; MongoDB storage health checks ping the configured database.

## Observability

`CarcassDataTelemetry` defines the shared `Carcass.Data` activity source and meter.

- Activities: `event-store.append`, `outbox.process-batch`, and `outbox.handle`.
- Metrics: `carcass.data.event.append.duration`, `carcass.data.events.appended`, `carcass.data.events.append.failures`, `carcass.data.outbox.handler.duration`, `carcass.data.outbox.processed`, `carcass.data.outbox.failed`, `carcass.data.outbox.retries`, `carcass.data.outbox.backlog`, `carcass.data.inbox.processed`, and `carcass.data.inbox.duplicates`.
- Tags: `carcass.aggregate_type`, `carcass.event_type`, `carcass.outbox_type`, `carcass.outcome`, `carcass.tenant_id`, and `carcass.correlation_id`.

