// MIT License
//
// Copyright (c) 2022-2026 Serhii Kokhan
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Diagnostics;
using System.Text.Json;
using Carcass.Core.Extensions;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.EventSourcing.Snapshotting;
using Carcass.Data.Core.Inbox;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Sessions.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Carcass.Benchmarks;

internal static class BenchmarkRunner
{
    private const int Iterations = 20_000;
    private const int RepositoryIterations = 2_000;
    private const int ConflictIterations = 1_000;
    private const int OutboxIterations = 500;
    private const int RegistrationIterations = 1_000;
    private const int WarmupRuns = 2;
    private const int MeasurementRuns = 5;

    public static void RunAll()
    {
        RunExtensionWorkloads();
        RunEventSourcingWorkloads();
        RunDeliveryAndSessionWorkloads();
        RunStartupWorkload();
    }

    private static void RunExtensionWorkloads()
    {
        int[] numbers = Enumerable.Range(0, 1_024).ToArray();
        DateOnly date = new(2026, 2, 20);

        Run(
            "String.ToSlug",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += "Hello World Example".ToSlug(64)!.Length;
                return checksum;
            }
        );
        Run(
            "String.ToSnakeCase",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += "OrderLineItem".ToSnakeCase()!.Length;
                return checksum;
            }
        );
        Run(
            "String.Truncate",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += "abcdefghijklmnopqrstuvwxyz".Truncate(12)!.Length;
                return checksum;
            }
        );
        Run(
            "DateOnly.AddBusinessDays",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += date.AddBusinessDays(i % 7).DayNumber;
                return checksum;
            }
        );
        Run(
            "DateOnly.StartOfMonth",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += date.StartOfMonth().DayNumber;
                return checksum;
            }
        );
        Run(
            "Enumerable.Page",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += numbers.Page(i % 4 + 1, 64).Count;
                return checksum;
            }
        );
        Run(
            "Enumerable.CountDistinct",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += numbers.CountDistinct();
                return checksum;
            }
        );
        Run(
            "Enumerable.TryGetFirst",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += numbers.TryGetFirst(value => value > i % 100, out int found) ? found : 0;
                return checksum;
            }
        );
        Run(
            "Int32.IsPrime",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += (i % 1_000).IsPrime() ? 1 : 0;
                return checksum;
            }
        );
        Run(
            "Decimal.PercentageOf",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                    checksum += (long) (((decimal) (i % 1_000)).PercentageOf(1_000m) * 100m);
                return checksum;
            }
        );
    }

    private static void RunEventSourcingWorkloads()
    {
        SystemTextJsonProvider eventProvider = new(
            new JsonSerializerOptions { TypeInfoResolver = BenchmarkJsonContext.Default }
        );
        SystemTextJsonProvider snapshotProvider = new(new JsonSerializerOptions());
        DomainEventTypeRegistry registry = BuildRegistry();
        DomainEventTypeRegistration registration = registry.GetRegistration("bench.counter");
        CounterIncremented sampleEvent = new(1);

        Run(
            "Event.Serialization",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    string payload = registration.Serialize(eventProvider, sampleEvent);
                    CounterIncremented roundTrip =
                        (CounterIncremented) registration.Deserialize(eventProvider, payload);
                    checksum += roundTrip.Amount;
                }

                return checksum;
            }
        );

        BenchmarkEventStore appendStore = new();
        EventSourcedAggregateRepository appendRepository = new(appendStore, snapshotProvider, registry);
        Run(
            "Event.AppendLoad",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    CounterAggregate aggregate = new() { Id = Guid.NewGuid() };
                    aggregate.Apply(sampleEvent);
                    appendRepository.SaveAggregateAsync(aggregate).GetAwaiter().GetResult();
                    CounterAggregate loaded = appendRepository
                        .LoadAggregateAsync<CounterAggregate>(aggregate.Id)
                        .GetAwaiter()
                        .GetResult();
                    checksum += loaded.Total;
                }

                return checksum;
            },
            RepositoryIterations
        );

        BenchmarkEventStore snapshotStore = new();
        BenchmarkSnapshotRepository snapshots = new();
        EventSourcedAggregateRepository snapshotRepository = new(
            snapshotStore,
            snapshotProvider,
            registry,
            snapshotRepository: snapshots,
            options: new EventSourcingOptions { SnapshotPolicy = SnapshotPolicy.Explicit }
        );
        Guid snapshotAggregateId = Guid.NewGuid();
        CounterAggregate snapshotAggregate = new() { Id = snapshotAggregateId };
        for (int i = 0; i < 30; i++)
            snapshotAggregate.Apply(sampleEvent);
        snapshotRepository.SaveAggregateAsync(snapshotAggregate).GetAwaiter().GetResult();
        snapshotRepository.SaveSnapshotAsync(snapshotAggregate).GetAwaiter().GetResult();
        for (int i = 0; i < 5; i++)
            snapshotAggregate.Apply(sampleEvent);
        snapshotRepository.SaveAggregateAsync(snapshotAggregate).GetAwaiter().GetResult();

        Run(
            "Snapshot.TailReplay",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    CounterAggregate loaded = snapshotRepository
                        .LoadAggregateAsync<CounterAggregate>(snapshotAggregateId)
                        .GetAwaiter()
                        .GetResult();
                    checksum += loaded.Total;
                }

                return checksum;
            },
            RepositoryIterations
        );

        DomainEventUpgraderDispatcher dispatcher = new(new BenchmarkUpgraderFactory());
        CounterIncrementedV1 legacyEvent = new(1);
        Run(
            "Event.Upcasting",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    CounterIncrementedV2 upgraded =
                        (CounterIncrementedV2) dispatcher.DispatchDomainEvent(legacyEvent);
                    checksum += upgraded.Amount;
                }

                return checksum;
            }
        );

        BenchmarkEventStore conflictStore = new();
        Guid conflictAggregateId = Guid.NewGuid();
        conflictStore.Seed(
            nameof(CounterAggregate),
            conflictAggregateId,
            new StoredEvent
            {
                AggregateType = nameof(CounterAggregate),
                AggregateId = conflictAggregateId,
                Version = 0,
                EventType = "bench.counter",
                Payload = "{\"Amount\":1}",
                OccurredAt = DateTime.UtcNow
            }
        );
        EventSourcedAggregateRepository conflictRepository = new(conflictStore, snapshotProvider, registry);
        CounterAggregate conflictingAggregate = new() { Id = conflictAggregateId };
        conflictingAggregate.Apply(sampleEvent);
        Run(
            "Event.ConcurrencyConflict",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        conflictRepository.SaveAggregateAsync(conflictingAggregate).GetAwaiter().GetResult();
                    }
                    catch (EventStreamConcurrencyException)
                    {
                        checksum++;
                    }
                }

                return checksum;
            },
            ConflictIterations
        );
    }

    private static void RunDeliveryAndSessionWorkloads()
    {
        BenchmarkOutboxStore outboxStore = new();
        OutboxProcessor outboxProcessor = new(outboxStore);
        DateTime outboxNow = DateTime.UtcNow;
        Run(
            "Outbox.Batch32",
            "batch",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    for (int messageIndex = 0; messageIndex < 32; messageIndex++)
                        outboxStore.AddAsync(
                            new OutboxMessage
                            {
                                Type = "bench.outbox",
                                Payload = "{}",
                                OccurredAt = outboxNow
                            }
                        ).GetAwaiter().GetResult();
                    int processed = outboxProcessor.ProcessBatchAsync(
                        32,
                        static (_, _) => Task.CompletedTask
                    ).GetAwaiter().GetResult();
                    checksum += processed;
                }

                return checksum;
            },
            OutboxIterations
        );

        InMemoryInboxStore inboxStore = new();
        int inboxSequence = 0;
        Run(
            "Inbox.Process",
            "ops",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    string messageId = $"bench-message-{++inboxSequence}";
                    if (inboxStore.TryBeginProcessingAsync(messageId).GetAwaiter().GetResult())
                    {
                        inboxStore.MarkProcessedAsync(messageId).GetAwaiter().GetResult();
                        checksum++;
                    }
                }

                return checksum;
            }
        );

        BenchmarkTransactionalSession session = new();
        Run(
            "Session.Transaction",
            "transaction",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    session.ExecuteInTransactionAsync(static _ => Task.CompletedTask).GetAwaiter().GetResult();
                    checksum++;
                }

                return checksum;
            }
        );
    }

    private static void RunStartupWorkload()
    {
        Run(
            "Startup.Registration",
            "registration",
            count =>
            {
                long checksum = 0;
                for (int i = 0; i < count; i++)
                {
                    ServiceCollection services = new();
                    services.AddCarcassEventSourcingDomainEvents();
                    services.AddCarcassDomainEvent<CounterIncremented>(
                        "bench.counter",
                        1,
                        serializer: static (_, domainEvent) =>
                            JsonSerializer.Serialize(domainEvent, BenchmarkJsonContext.Default.CounterIncremented),
                        deserializer: static (_, payload) =>
                            JsonSerializer.Deserialize(payload, BenchmarkJsonContext.Default.CounterIncremented)
                    );
                    using ServiceProvider provider = services.BuildServiceProvider();
                    IDomainEventTypeRegistry resolved = provider.GetRequiredService<IDomainEventTypeRegistry>();
                    checksum += resolved.Registrations.Count;
                }

                return checksum;
            },
            RegistrationIterations
        );
    }

    private static DomainEventTypeRegistry BuildRegistry()
    {
        DomainEventTypeRegistry registry = new();
        registry.Register<CounterIncremented>(
            "bench.counter",
            1,
            serializer: static (_, domainEvent) =>
                JsonSerializer.Serialize(domainEvent, BenchmarkJsonContext.Default.CounterIncremented),
            deserializer: static (_, payload) =>
                JsonSerializer.Deserialize(payload, BenchmarkJsonContext.Default.CounterIncremented)
        );
        return registry;
    }

    private static void Run(
        string name,
        string unit,
        Func<int, long> workload,
        int iterations = Iterations
    )
    {
        for (int run = 0; run < WarmupRuns; run++)
        {
            long warmupChecksum = workload(iterations);
            GC.KeepAlive(warmupChecksum);
        }

        double bestNanoseconds = double.MaxValue;
        long bestAllocatedBytes = long.MaxValue;
        for (int run = 0; run < MeasurementRuns; run++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            long started = Stopwatch.GetTimestamp();
            long checksum = workload(iterations);
            TimeSpan elapsed = Stopwatch.GetElapsedTime(started);
            long allocatedAfter = GC.GetAllocatedBytesForCurrentThread();
            double nanoseconds = elapsed.TotalMilliseconds * 1_000_000 / iterations;
            long allocated = allocatedAfter - allocatedBefore;
            if (nanoseconds < bestNanoseconds)
            {
                bestNanoseconds = nanoseconds;
                bestAllocatedBytes = allocated;
            }

            GC.KeepAlive(checksum);
        }

        Console.WriteLine(
            $"{name,-28} {bestNanoseconds,10:F1} ns/{unit} {bestAllocatedBytes / (double) iterations,10:F1} B/{unit}"
        );
    }
}