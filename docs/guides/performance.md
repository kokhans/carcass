# Performance Measurement and Benchmark Results

The benchmark console lives in `benchmarks/Carcass.Benchmarks` and uses only the .NET base class library plus Carcass projects. It does not reference BenchmarkDotNet or another benchmarking framework.

## Run

```bash
dotnet run --project benchmarks/Carcass.Benchmarks -c Release
```

Every workload runs from this one command. The console uses deterministic inputs, two warmup runs, five measurement runs, Release compilation, `GC.GetAllocatedBytesForCurrentThread`, and the best elapsed time from the measurement runs. Results report nanoseconds per operation and allocated bytes per operation.

## Workloads

- String helpers: `String.ToSlug`, `String.ToSnakeCase`, `String.Truncate`.
- Date helpers: `DateOnly.AddBusinessDays`, `DateOnly.StartOfMonth`.
- Collection helpers: `Enumerable.Page`, `Enumerable.CountDistinct`, `Enumerable.TryGetFirst`.
- Numeric helpers: `Int32.IsPrime`, `Decimal.PercentageOf`.
- Event serialization: source-generated serializer delegates through `DomainEventTypeRegistration`.
- Event append and load: `EventSourcedAggregateRepository` against an in-memory event store fake.
- Snapshot and tail replay: snapshot load plus tail replay of five events.
- Upcasting: `DomainEventUpgraderDispatcher` with a one-step `IDomainEventUpgrader`.
- Concurrency conflict: `EventSourcedAggregateRepository` append conflict path with `EventStreamConcurrencyException`.
- Outbox batch processing: `OutboxProcessor.ProcessBatchAsync` with 32 messages per batch.
- Inbox handling: `InMemoryInboxStore` begin and mark-processed path.
- Session transaction: `ExecuteInTransactionAsync` over a fake `ITransactionalSession<Guid>`.
- Startup registration: dependency injection registration, provider build, and `IDomainEventTypeRegistry` resolution.

The data workloads use in-memory fakes and provider-neutral core services so the measurements isolate Carcass overhead without requiring external services. Database engine latency, network round trips, and provider-specific SQL or MongoDB execution are outside these numbers.

## Initial and Current Results

The initial and current columns are two recorded Release runs on the same macOS arm64 machine. The extension cleanup removed duplicate declarations and the retained hot-path method bodies were unchanged, so the retained extension measurements verify stability rather than an algorithm change. The delta column is the percentage change from the initial run to the current run.

| Workload                   | Initial ns/op | Current ns/op | Delta | Current B/op |
| -------------------------- | ------------: | ------------: | ----: | -----------: |
| `String.ToSlug`            |         159.3 |         154.7 | -2.9% |        176.0 |
| `String.ToSnakeCase`       |         932.5 |         918.0 | -1.6% |        112.1 |
| `String.Truncate`          |           4.9 |           4.9 |  0.0% |         48.0 |
| `DateOnly.AddBusinessDays` |           8.4 |           8.1 | -3.6% |          0.0 |
| `DateOnly.StartOfMonth`    |           6.4 |           6.4 |  0.0% |          0.0 |
| `Enumerable.Page`          |         105.8 |         105.7 | -0.1% |        432.0 |
| `Enumerable.CountDistinct` |        7046.3 |        7119.7 | +1.0% |      58692.8 |
| `Enumerable.TryGetFirst`   |         149.3 |         149.5 | +0.1% |         88.0 |
| `Int32.IsPrime`            |           4.0 |           4.0 |  0.0% |          0.0 |
| `Decimal.PercentageOf`     |          50.5 |          53.6 | +6.1% |          0.0 |

All retained extension workloads remain within the ten percent regression threshold.

The current run measured the event sourcing, delivery, session, and startup workloads as follows.

| Workload                    |                 Result |             Allocated |
| --------------------------- | ---------------------: | --------------------: |
| `Event.Serialization`       |            566.1 ns/op |            152.0 B/op |
| `Event.AppendLoad`          |           3242.4 ns/op |           1568.1 B/op |
| `Snapshot.TailReplay`       |           4854.9 ns/op |           1944.0 B/op |
| `Event.Upcasting`           |            111.1 ns/op |            200.0 B/op |
| `Event.ConcurrencyConflict` |           5654.2 ns/op |           1880.0 B/op |
| `Outbox.Batch32`            |       24317.4 ns/batch |        9984.0 B/batch |
| `Inbox.Process`             |            194.5 ns/op |            152.0 B/op |
| `Session.Transaction`       |   356.2 ns/transaction |     0.0 B/transaction |
| `Startup.Registration`      | 5998.6 ns/registration | 7416.2 B/registration |

## Regression Rule

Compare changes on the same machine, operating system, runtime version, and Release configuration. Treat a regression greater than ten percent on any workload as a failure unless the change includes a documented reason and an updated baseline. Update the initial and current tables from actual benchmark output; do not estimate results or copy numbers between machines. Rerun the full benchmark command before changing a documented baseline.

## Measurement Process

1. Build the solution in Release before running the benchmark console.
2. Close background applications that consume CPU or memory.
3. Run the benchmark console from a clean working directory.
4. Keep the runtime identifier, operating system, CPU, and SDK version fixed when comparing runs.
5. Record elapsed time and allocated bytes for every workload.
6. Repeat the run when a number is outside the expected range and investigate noise before changing code.
7. Compare the best result from the same machine and configuration, not results from different machines.

```bash
dotnet build benchmarks/Carcass.Benchmarks/Carcass.Benchmarks.csproj -c Release
dotnet run --project benchmarks/Carcass.Benchmarks/Carcass.Benchmarks.csproj -c Release --no-build
```

## Interpreting Results

- **Elapsed nanoseconds** measure throughput of one operation in the loop. Lower is better.
- **Allocated bytes** measure allocations observed on the current thread. Lower allocation pressure generally reduces GC pauses in high-throughput services.
- **Outbox batch** is reported per batch of 32 messages, not per message.
- **Startup registration** measures dependency injection registration, provider construction, and registry resolution. It does not measure application assembly loading or external I/O.
- **Event append/load and snapshot replay** use in-memory stores. They isolate Carcass repository, serialization, telemetry, and snapshot behavior. Provider database latency is separate.

Do not optimize a benchmark by removing required metadata, validation, telemetry, or error handling. If a change trades one workload for another, document the trade-off and update the baseline.

## Event Sourcing Cost Drivers

The event-related benchmark paths are sensitive to:

- Source-generated serializer delegates versus reflection serialization.
- Event registration count and registry lookup cost.
- Metadata enrichment from tenant, user, and correlation accessors.
- Snapshot payload size and deserialization frequency.
- Upgrader chain length.
- Stream event count and version continuity checks.
- Activity and metric listeners attached in the measured process.

Snapshot policy trades write cost for load cost. `Always` pays snapshot serialization on every save. `Every(interval)` amortizes snapshot writes. `Explicit` lets application code decide when replay cost must be reduced.

## Outbox and Inbox Cost Drivers

- Batch size and pending message count.
- Handler duration and failure rate.
- Retry scheduling frequency.
- Outbox store query and mark-processed cost.
- Inbox duplicate checks and concurrent message handling.
- Activity and metric emission per message.

Keep the outbox handler fast. Move slow external calls to a dedicated delivery worker or use a transport adapter so the outbox transaction does not hold locks while calling external systems.

## Regression Review

When a benchmark exceeds the ten percent threshold:

1. Confirm the measurement on a clean Release build.
2. Inspect the changed code path for new allocations, reflection, synchronous blocking, logging, or telemetry overhead.
3. Check whether the workload is measuring a new feature or different input.
4. Add or update a targeted unit test for the changed behavior.
5. Update the documented baseline only after the team accepts the change.

## AOT Benchmarking

The benchmark console measures JIT execution. Native AOT performance requires a separate publish and measurement because startup time, reflection elimination, and code generation differ. Use the AOT smoke sample for correctness and trimming, and add AOT measurements when startup or binary size becomes a release requirement.

