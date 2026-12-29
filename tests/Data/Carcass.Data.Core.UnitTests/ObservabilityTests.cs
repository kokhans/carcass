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
using System.Diagnostics.Metrics;
using System.Text.Json;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Diagnostics;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.HealthChecks;
using Carcass.Data.Core.Inbox;
using Carcass.Data.Core.Outbox;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Data.Core.UnitTests;

public sealed class ObservabilityTests
{
    [Fact]
    public async Task GivenOutboxBacklog_WhenHealthChecked_ThenShouldReportThresholdState()
    {
        InMemoryOutboxStore outbox = new();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        OutboxHealthCheck healthCheck = new(outbox, timeProvider, warningThreshold: 2, failureThreshold: 3);
        HealthCheckContext context = new();

        HealthCheckResult empty = await healthCheck.CheckHealthAsync(context);
        await outbox.AddAsync(
            new OutboxMessage { Type = "test", Payload = "one", OccurredAt = timeProvider.UtcNow.UtcDateTime }
        );
        await outbox.AddAsync(
            new OutboxMessage { Type = "test", Payload = "two", OccurredAt = timeProvider.UtcNow.UtcDateTime }
        );
        HealthCheckResult degraded = await healthCheck.CheckHealthAsync(context);
        await outbox.AddAsync(
            new OutboxMessage { Type = "test", Payload = "three", OccurredAt = timeProvider.UtcNow.UtcDateTime }
        );
        HealthCheckResult unhealthy = await healthCheck.CheckHealthAsync(context);

        empty.Status.ShouldBe(HealthStatus.Healthy);
        degraded.Status.ShouldBe(HealthStatus.Degraded);
        degraded.Data["pending"].ShouldBe(2);
        unhealthy.Status.ShouldBe(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task GivenEventStoreAndOutbox_WhenOperationsRun_ThenShouldEmitActivitiesAndMetrics()
    {
        List<string> activities = [];
        List<string> instruments = [];
        List<string> measurements = [];
        using ActivityListener activityListener = new()
        {
            ShouldListenTo = source => source.Name == CarcassDataTelemetry.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStarted = activity => activities.Add(activity.OperationName)
        };
        ActivitySource.AddActivityListener(activityListener);
        using MeterListener meterListener = new();
        meterListener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name != CarcassDataTelemetry.MeterName)
                return;

            instruments.Add(instrument.Name);
            listener.EnableMeasurementEvents(instrument);
        };
        meterListener.SetMeasurementEventCallback<long>((instrument, _, _, _) =>
            measurements.Add(instrument.Name)
        );
        meterListener.SetMeasurementEventCallback<int>((instrument, _, _, _) =>
            measurements.Add(instrument.Name)
        );
        meterListener.SetMeasurementEventCallback<double>((instrument, _, _, _) =>
            measurements.Add(instrument.Name)
        );
        meterListener.Start();

        InMemoryEventStore eventStore = new();
        DomainEventTypeRegistry registry = new();
        registry.Register<ObservableEvent>("tests.observable");
        EventSourcedAggregateRepository repository = new(
            eventStore,
            new SystemTextJsonProvider(new JsonSerializerOptions()),
            registry
        );
        ObservableAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new ObservableEvent("value"));
        await repository.SaveAggregateAsync(aggregate);

        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        InMemoryOutboxStore outbox = new();
        OutboxMessage message = new()
        {
            Type = "test",
            Payload = "payload",
            OccurredAt = timeProvider.UtcNow.UtcDateTime
        };
        await outbox.AddAsync(message);
        OutboxProcessor processor = new(outbox, timeProvider);
        await processor.ProcessBatchAsync(10, (_, _) => Task.CompletedTask);
        InMemoryInboxStore inbox = new();
        await inbox.TryBeginProcessingAsync("message-1");
        await inbox.TryBeginProcessingAsync("message-1");
        await inbox.MarkProcessedAsync("message-1");

        activities.ShouldContain("event-store.append");
        activities.ShouldContain("outbox.process-batch");
        activities.ShouldContain("outbox.handle");
        instruments.ShouldContain("carcass.data.event.append.duration");
        instruments.ShouldContain("carcass.data.events.appended");
        instruments.ShouldContain("carcass.data.outbox.processed");
        instruments.ShouldContain("carcass.data.outbox.backlog");
        instruments.ShouldContain("carcass.data.inbox.duplicates");
        instruments.ShouldContain("carcass.data.inbox.processed");
        measurements.ShouldContain("carcass.data.events.appended");
        measurements.ShouldContain("carcass.data.outbox.processed");
        measurements.ShouldContain("carcass.data.inbox.duplicates");
    }

    private sealed class ObservableAggregate : Aggregate
    {
        protected override void When(IDomainEvent @event)
        {
        }
    }

    private sealed record ObservableEvent(string Value) : IDomainEvent;

    private sealed class InMemoryEventStore : IEventStore
    {
        private readonly List<StoredEvent> _events = [];

        public Task<long> AppendEventsAsync(
            string aggregateType,
            Guid aggregateId,
            long expectedVersion,
            IReadOnlyCollection<StoredEvent> events,
            CancellationToken cancellationToken = default
        )
        {
            long version = expectedVersion;
            foreach (StoredEvent storedEvent in events)
            {
                version++;
                storedEvent.Version = version;
                _events.Add(storedEvent);
            }

            return Task.FromResult(version);
        }

        public Task<IReadOnlyList<StoredEvent>> LoadEventsAsync(
            string aggregateType,
            Guid aggregateId,
            long fromVersion = 0,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<StoredEvent>>(_events.ToArray());
    }
}