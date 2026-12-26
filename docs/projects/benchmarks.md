# Benchmarks

`benchmarks/Carcass.Benchmarks` is a dependency-free Release console project that measures Carcass hot paths and infrastructure flows.

## Run

```bash
dotnet run --project benchmarks/Carcass.Benchmarks -c Release
```

The console performs:

- Warmup runs before measurement.
- Multiple deterministic measurement runs.
- `Stopwatch.GetTimestamp` elapsed time.
- `GC.GetAllocatedBytesForCurrentThread` allocation measurement.
- Best result selection for each workload.

## Workloads

| Workload                    | Area                                    |
| --------------------------- | --------------------------------------- |
| `String.ToSlug`             | String extension                        |
| `String.ToSnakeCase`        | String extension                        |
| `String.Truncate`           | String extension                        |
| `DateOnly.AddBusinessDays`  | Date extension                          |
| `DateOnly.StartOfMonth`     | Date extension                          |
| `Enumerable.Page`           | Collection extension                    |
| `Enumerable.CountDistinct`  | Collection extension                    |
| `Enumerable.TryGetFirst`    | Collection extension                    |
| `Int32.IsPrime`             | Numeric extension                       |
| `Decimal.PercentageOf`      | Numeric extension                       |
| `Event.Serialization`       | Event registration serializer delegates |
| `Event.AppendLoad`          | Aggregate repository append and load    |
| `Snapshot.TailReplay`       | Snapshot load plus tail replay          |
| `Event.Upcasting`           | Upgrader dispatcher                     |
| `Event.ConcurrencyConflict` | Optimistic concurrency failure          |
| `Outbox.Batch32`            | Outbox batch processing of 32 messages  |
| `Inbox.Process`             | Inbox begin and mark-processed          |
| `Session.Transaction`       | Transactional session extension         |
| `Startup.Registration`      | DI registration and registry resolution |

## Benchmark Infrastructure

- `BenchmarkEventStore` provides event stream append, load, concurrency conflicts, and seeding.
- `BenchmarkSnapshotRepository` stores snapshots in memory.
- `BenchmarkUpgrader` and `BenchmarkUpgraderFactory` provide a deterministic one-step upgrade.
- `BenchmarkTransactionalSession` implements `ITransactionalSession<Guid>`.
- `BenchmarkOutboxStore` removes processed messages to keep batch measurements bounded.
- `BenchmarkJsonContext` provides source-generated serialization for `CounterIncremented`.

## Interpreting Results

- Nanoseconds are per operation, per transaction, per registration, or per batch depending on the workload.
- Allocated bytes are per operation unless the unit explicitly says `batch` or `registration`.
- `Event.AppendLoad`, `Snapshot.TailReplay`, and `Session.Transaction` use in-memory fakes. They measure Carcass repository, serialization, telemetry, and session overhead, not database engine latency.
- `Event.ConcurrencyConflict` measures the exception and telemetry path; it is expected to allocate more than successful append.
- `Outbox.Batch32` allocates the batch and per-message telemetry structures; compare batches with the same message count.

## Results and Regression Policy

Recorded initial and current results are in `docs/guides/performance.md`.

The regression threshold is ten percent for each workload. Compare results on the same operating system, architecture, runtime version, and Release build. Update the recorded baseline only after a real benchmark run.

## Adding a Workload

1. Add deterministic input creation outside the measured loop where possible.
2. Keep the loop synchronized to preserve thread-local allocation measurement.
3. Return a checksum so the JIT cannot remove the operation.
4. Use a meaningful unit such as `ops`, `batch`, or `registration`.
5. Document the workload in this file and in `docs/guides/performance.md`.
6. Update the recorded results from an actual Release run.
7. Avoid adding a third-party benchmarking dependency without approval.

