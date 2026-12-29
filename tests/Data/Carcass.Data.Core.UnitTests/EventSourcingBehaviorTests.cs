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

using System.Text.Json;
using System.Text.Json.Serialization;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.EventSourcing.Snapshotting;
using Carcass.Data.Core.EventSourcing.Snapshotting.Abstracts;
using Carcass.Data.Core.EventSourcing.Snapshotting.Repositories.Abstracts;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Data.Core.UnitTests;

public sealed class EventSourcingBehaviorTests
{
    [Fact]
    public void GivenDomainEventRegistry_WhenRegisteringInvalidState_ThenShouldFailClearly()
    {
        DomainEventTypeRegistry registry = new();

        registry.Register<TestEvent>("tests.test-event");
        Should.Throw<InvalidOperationException>(() => registry.Register<OtherEvent>("tests.test-event"));
        Should.Throw<InvalidOperationException>(() => registry.Register<TestEvent>("tests.other-event"));
        Should.Throw<InvalidOperationException>(() => registry.GetRegistration("tests.missing"));
        Should.Throw<InvalidOperationException>(() => registry.GetRegistration(typeof(OtherEvent)));
        registry.GetRegistration("tests.test-event").SchemaVersion.ShouldBe(1);
        registry.GetRegistration(typeof(TestEvent)).EventName.ShouldBe("tests.test-event");
    }

    [Fact]
    public async Task GivenRepository_WhenSavingAndLoading_ThenShouldUseStableNamesAndMetadata()
    {
        InMemoryEventStore eventStore = new();
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        DomainEventTypeRegistry registry = new();
        registry.Register<TestEvent>("tests.test-event", 2);
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 4, 5, 6, 7, 8, TimeSpan.Zero));
        EventSourcedAggregateRepository repository = new(
            eventStore,
            serializationProvider,
            registry,
            timeProvider: timeProvider,
            tenantIdAccessor: new Testing.StaticTenantIdAccessor("tenant-a"),
            userIdAccessor: new Testing.StaticUserIdAccessor("user-1"),
            correlationIdAccessor: new Testing.StaticCorrelationIdAccessor("correlation-1")
        );
        TestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new TestEvent("value"));

        await repository.SaveAggregateAsync(aggregate);
        TestAggregate loaded = await repository.LoadAggregateAsync<TestAggregate>(aggregate.Id);

        StoredEvent storedEvent = eventStore.Events.ShouldHaveSingleItem();
        storedEvent.EventType.ShouldBe("tests.test-event");
        storedEvent.EventId.ShouldNotBe(Guid.Empty);
        storedEvent.OccurredAt.ShouldBe(timeProvider.UtcNow.UtcDateTime);
        storedEvent.TenantId.ShouldBe("tenant-a");
        storedEvent.UserId.ShouldBe("user-1");
        storedEvent.CorrelationId.ShouldBe("correlation-1");
        loaded.Value.ShouldBe("value");
    }

    [Fact]
    public async Task GivenRepository_WhenAccessorsAreMissing_ThenShouldNotInventMetadata()
    {
        InMemoryEventStore eventStore = new();
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        DomainEventTypeRegistry registry = new();
        registry.Register<TestEvent>("tests.test-event");
        EventSourcedAggregateRepository repository = new(eventStore, serializationProvider, registry);
        TestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new TestEvent("value"));

        await repository.SaveAggregateAsync(aggregate);

        StoredEvent storedEvent = eventStore.Events.ShouldHaveSingleItem();
        storedEvent.TenantId.ShouldBeNull();
        storedEvent.UserId.ShouldBeNull();
        storedEvent.CorrelationId.ShouldBeNull();
    }

    [Fact]
    public async Task GivenRepository_WhenEventTypeWasRenamed_ThenShouldReplayThroughStableName()
    {
        InMemoryEventStore eventStore = new();
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        DomainEventTypeRegistry registry = new();
        registry.Register<TestEvent>("orders.test-event");
        EventSourcedAggregateRepository repository = new(eventStore, serializationProvider, registry);
        TestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new TestEvent("renamed"));

        await repository.SaveAggregateAsync(aggregate);
        TestAggregate loaded = await repository.LoadAggregateAsync<TestAggregate>(aggregate.Id);

        loaded.Value.ShouldBe("renamed");
        eventStore.Events.ShouldHaveSingleItem().EventType.ShouldBe("orders.test-event");
    }

    [Fact]
    public async Task GivenRepository_WhenUpgraderChainIsRegistered_ThenShouldReplayThroughAllSteps()
    {
        Guid aggregateId = Guid.NewGuid();
        InMemoryEventStore eventStore = new();
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        eventStore.Seed(
            nameof(UpgradeAggregate),
            aggregateId,
            0,
            new StoredEvent
            {
                EventType = "tests.v1",
                Payload = serializationProvider.Serialize(new V1Event("original")),
                OccurredAt = DateTime.UtcNow
            }
        );
        DomainEventTypeRegistry registry = new();
        registry.Register<V1Event>("tests.v1");
        registry.Register<CurrentEvent>("tests.current", 2);

        ServiceCollection services = new();
        DomainEventUpgraderRegistrar registrar = new();
        registrar.AddDomainEventUpgrader<V1Event, V1ToV2Upgrader>();
        registrar.AddDomainEventUpgrader<V2Event, V2ToCurrentUpgrader>();
        registrar.Register(services);
        services.AddCarcassEventSourcingDomainEvents();
        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        using IServiceScope scope = serviceProvider.CreateScope();
        IDomainEventUpgraderDispatcher dispatcher =
            scope.ServiceProvider.GetRequiredService<IDomainEventUpgraderDispatcher>();
        EventSourcedAggregateRepository repository = new(
            eventStore,
            serializationProvider,
            registry,
            dispatcher
        );

        UpgradeAggregate loaded = await repository.LoadAggregateAsync<UpgradeAggregate>(aggregateId);

        loaded.Value.ShouldBe("original-v2-current");
    }

    [Fact]
    public async Task GivenRepository_WhenEventIsNotRegistered_ThenShouldFailClearly()
    {
        Guid aggregateId = Guid.NewGuid();
        InMemoryEventStore eventStore = new();
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        eventStore.Seed(
            nameof(TestAggregate),
            aggregateId,
            0,
            new StoredEvent { EventType = "tests.missing", Payload = "{}", OccurredAt = DateTime.UtcNow }
        );
        EventSourcedAggregateRepository repository = new(
            eventStore,
            serializationProvider,
            new DomainEventTypeRegistry()
        );

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            repository.LoadAggregateAsync<TestAggregate>(aggregateId)
        );
        exception.Message.ShouldContain("tests.missing");
    }

    [Fact]
    public void GivenUpgraderDispatcher_WhenUpgraderFailsOrLoops_ThenShouldFailClearly()
    {
        ServiceCollection services = new();
        DomainEventUpgraderRegistrar registrar = new();
        registrar.AddDomainEventUpgrader<TestEvent, FailingUpgrader>();
        registrar.Register(services);
        services.AddCarcassEventSourcingDomainEvents();
        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        using IServiceScope scope = serviceProvider.CreateScope();
        IDomainEventUpgraderDispatcher dispatcher =
            scope.ServiceProvider.GetRequiredService<IDomainEventUpgraderDispatcher>();

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            dispatcher.DispatchDomainEvent(new TestEvent("value"))
        );
        exception.InnerException.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task GivenRepository_WhenSnapshotPolicyIsDisabled_ThenShouldNotWriteSnapshots()
    {
        InMemoryEventStore eventStore = new();
        FakeSnapshotRepository snapshots = new();
        EventSourcedAggregateRepository repository = BuildRepository(eventStore, snapshots, SnapshotPolicy.Disabled);
        TestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new TestEvent("value"));

        await repository.SaveAggregateAsync(aggregate);

        snapshots.Saved.ShouldBeEmpty();
        await Should.ThrowAsync<InvalidOperationException>(() => repository.SaveSnapshotAsync(aggregate));
    }

    [Fact]
    public async Task GivenRepository_WhenSnapshotPolicyIsExplicit_ThenShouldWriteOnlyOnExplicitCallAndReplayTail()
    {
        InMemoryEventStore eventStore = new();
        FakeSnapshotRepository snapshots = new();
        EventSourcedAggregateRepository repository = BuildRepository(eventStore, snapshots, SnapshotPolicy.Explicit);
        Guid aggregateId = Guid.NewGuid();
        TestAggregate aggregate = new() { Id = aggregateId };
        aggregate.Apply(new TestEvent("first"));

        await repository.SaveAggregateAsync(aggregate);
        snapshots.Saved.ShouldBeEmpty();
        await repository.SaveSnapshotAsync(aggregate);
        snapshots.Saved.Count.ShouldBe(1);

        aggregate.Apply(new TestEvent("second"));
        await repository.SaveAggregateAsync(aggregate);
        snapshots.Saved.Count.ShouldBe(1);
        TestAggregate loaded = await repository.LoadAggregateAsync<TestAggregate>(aggregateId);

        loaded.Value.ShouldBe("second");
        snapshots.LoadedCount.ShouldBe(1);
    }

    [Fact]
    public async Task GivenRepository_WhenSnapshotPolicyIsInterval_ThenShouldWriteAtConfiguredInterval()
    {
        InMemoryEventStore eventStore = new();
        FakeSnapshotRepository snapshots = new();
        EventSourcedAggregateRepository repository = BuildRepository(eventStore, snapshots, SnapshotPolicy.Every(2));
        TestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new TestEvent("first"));
        aggregate.Apply(new TestEvent("second"));

        await repository.SaveAggregateAsync(aggregate);
        snapshots.SaveCalls.ShouldBe(1);
        snapshots.Saved[0].TakeSnapshotAfterEventsCount.ShouldBe(2);

        aggregate.Apply(new TestEvent("third"));
        await repository.SaveAggregateAsync(aggregate);
        snapshots.SaveCalls.ShouldBe(1);

        aggregate.Apply(new TestEvent("fourth"));
        await repository.SaveAggregateAsync(aggregate);
        snapshots.SaveCalls.ShouldBe(2);
    }

    [Fact]
    public async Task GivenRepository_WhenSnapshotVersionIsInvalid_ThenShouldFailClearly()
    {
        Guid aggregateId = Guid.NewGuid();
        InMemoryEventStore eventStore = new();
        FakeSnapshotRepository snapshots = new();
        snapshots.Saved.Add(
            new FakeSnapshot
            {
                AggregateKey = $"TestAggregate:{aggregateId:D}",
                AggregateSchemaVersion = -2,
                Payload = "{}",
                TakeSnapshotAfterEventsCount = 1
            }
        );
        EventSourcedAggregateRepository repository = BuildRepository(eventStore, snapshots, SnapshotPolicy.Explicit);

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            repository.LoadAggregateAsync<TestAggregate>(aggregateId)
        );
        exception.Message.ShouldContain("Snapshot version");
    }

    [Fact]
    public async Task GivenRepository_WhenStoreReportsConflict_ThenExceptionShouldExposeDetails()
    {
        InMemoryEventStore eventStore = new();
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        DomainEventTypeRegistry registry = new();
        registry.Register<TestEvent>("tests.test-event");
        EventSourcedAggregateRepository repository = new(eventStore, serializationProvider, registry);
        Guid aggregateId = Guid.NewGuid();
        eventStore.Seed(
            nameof(TestAggregate),
            aggregateId,
            0,
            new StoredEvent { EventType = "tests.test-event", Payload = "{}", OccurredAt = DateTime.UtcNow }
        );
        TestAggregate aggregate = new() { Id = aggregateId };
        aggregate.Apply(new TestEvent("conflict"));

        EventStreamConcurrencyException exception = await Should.ThrowAsync<EventStreamConcurrencyException>(() =>
            repository.SaveAggregateAsync(aggregate)
        );
        exception.AggregateType.ShouldBe(nameof(TestAggregate));
        exception.AggregateId.ShouldBe(aggregateId);
        exception.ExpectedVersion.ShouldBe(-1);
        exception.ActualVersion.ShouldBe(0);
    }

    [Fact]
    public async Task GivenRepository_WhenUsingSourceGeneratedSerialization_ThenShouldRoundTrip()
    {
        InMemoryEventStore eventStore = new();
        SystemTextJsonProvider serializationProvider = new(
            new JsonSerializerOptions { TypeInfoResolver = EventSourcingJsonContext.Default }
        );
        DomainEventTypeRegistry registry = new();
        registry.Register<RegisteredEvent>(
            "tests.registered",
            1,
            serializer: static (_, domainEvent) =>
                JsonSerializer.Serialize(domainEvent, EventSourcingJsonContext.Default.RegisteredEvent),
            deserializer: static (_, payload) =>
                JsonSerializer.Deserialize(payload, EventSourcingJsonContext.Default.RegisteredEvent)
        );
        EventSourcedAggregateRepository repository = new(eventStore, serializationProvider, registry);
        TestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new RegisteredEvent("source-generated"));

        await repository.SaveAggregateAsync(aggregate);
        TestAggregate loaded = await repository.LoadAggregateAsync<TestAggregate>(aggregate.Id);

        loaded.Value.ShouldBe("source-generated");
    }

    private static EventSourcedAggregateRepository BuildRepository(
        InMemoryEventStore eventStore,
        FakeSnapshotRepository snapshots,
        SnapshotPolicy policy
    )
    {
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        DomainEventTypeRegistry registry = new();
        registry.Register<TestEvent>("tests.test-event");
        return new EventSourcedAggregateRepository(
            eventStore,
            serializationProvider,
            registry,
            snapshotRepository: snapshots,
            options: new EventSourcingOptions { SnapshotPolicy = policy }
        );
    }

    private sealed class TestAggregate : Aggregate
    {
        public string? Value { get; private set; }

        protected override void When(IDomainEvent @event)
        {
            if (@event is TestEvent testEvent)
                Value = testEvent.Value;
            else if (@event is RegisteredEvent registeredEvent)
                Value = registeredEvent.Value;
        }
    }

    private sealed class UpgradeAggregate : Aggregate
    {
        public string? Value { get; private set; }

        protected override void When(IDomainEvent @event)
        {
            if (@event is CurrentEvent currentEvent)
                Value = currentEvent.Value;
        }
    }

    private sealed record TestEvent(string Value) : IDomainEvent;

    private sealed record OtherEvent(string Value) : IDomainEvent;

    private sealed record V1Event(string Value) : IDomainEvent;

    private sealed record V2Event(string Value) : IDomainEvent;

    private sealed record CurrentEvent(string Value) : IDomainEvent;

    public sealed class V1ToV2Upgrader : IDomainEventUpgrader
    {
        public IDomainEvent UpgradeDomainEvent(IDomainEvent domainEvent)
        {
            V1Event v1 = (V1Event) domainEvent;
            return new V2Event($"{v1.Value}-v2");
        }
    }

    public sealed class V2ToCurrentUpgrader : IDomainEventUpgrader
    {
        public IDomainEvent UpgradeDomainEvent(IDomainEvent domainEvent)
        {
            V2Event v2 = (V2Event) domainEvent;
            return new CurrentEvent($"{v2.Value}-current");
        }
    }

    public sealed class FailingUpgrader : IDomainEventUpgrader
    {
        public IDomainEvent UpgradeDomainEvent(IDomainEvent domainEvent) =>
            throw new InvalidOperationException("upgrader failed");
    }

    private sealed class FakeSnapshot : ISnapshot
    {
        public string AggregateKey { get; set; } = string.Empty;
        public long AggregateSchemaVersion { get; set; }
        public string? Payload { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public long TakeSnapshotAfterEventsCount { get; set; }
    }

    private sealed class FakeSnapshotRepository : ISnapshotRepository
    {
        public List<FakeSnapshot> Saved { get; } = [];
        public int LoadedCount { get; private set; }
        public int SaveCalls { get; private set; }

        public Task<ISnapshot?> LoadSnapshotAsync(string aggregateKey, CancellationToken cancellationToken = default)
        {
            LoadedCount++;
            return Task.FromResult<ISnapshot?>(
                Saved.LastOrDefault(snapshot => snapshot.AggregateKey == aggregateKey)
            );
        }

        public Task SaveSnapshotAsync(
            string aggregateKey,
            long aggregateSchemaVersion,
            string? payload,
            long takeSnapshotAfterEventsCount,
            CancellationToken cancellationToken = default
        )
        {
            SaveCalls++;
            FakeSnapshot? existing = Saved.LastOrDefault(snapshot => snapshot.AggregateKey == aggregateKey);
            if (existing is null)
            {
                Saved.Add(
                    new FakeSnapshot
                    {
                        AggregateKey = aggregateKey,
                        AggregateSchemaVersion = aggregateSchemaVersion,
                        Payload = payload,
                        TakeSnapshotAfterEventsCount = takeSnapshotAfterEventsCount
                    }
                );
            }
            else
            {
                existing.AggregateSchemaVersion = aggregateSchemaVersion;
                existing.Payload = payload;
                existing.TakeSnapshotAfterEventsCount = takeSnapshotAfterEventsCount;
            }

            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryEventStore : IEventStore
    {
        public List<StoredEvent> Events { get; } = [];

        public void Seed(
            string aggregateType,
            Guid aggregateId,
            long version,
            StoredEvent storedEvent
        )
        {
            storedEvent.AggregateType = aggregateType;
            storedEvent.AggregateId = aggregateId;
            storedEvent.Version = version;
            Events.Add(storedEvent);
        }

        public Task<long> AppendEventsAsync(
            string aggregateType,
            Guid aggregateId,
            long expectedVersion,
            IReadOnlyCollection<StoredEvent> events,
            CancellationToken cancellationToken = default
        )
        {
            long current = Events
                .Where(item => item.AggregateType == aggregateType && item.AggregateId == aggregateId)
                .Select(item => item.Version)
                .DefaultIfEmpty(-1)
                .Max();
            if (current != expectedVersion)
                throw new EventStreamConcurrencyException(aggregateType, aggregateId, expectedVersion, current);

            long version = expectedVersion;
            foreach (StoredEvent storedEvent in events)
            {
                version++;
                storedEvent.Version = version;
                Events.Add(storedEvent);
            }

            return Task.FromResult(version);
        }

        public Task<IReadOnlyList<StoredEvent>> LoadEventsAsync(
            string aggregateType,
            Guid aggregateId,
            long fromVersion = 0,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<StoredEvent>>(
            Events
                .Where(item => item.AggregateType == aggregateType &&
                               item.AggregateId == aggregateId &&
                               item.Version >= fromVersion)
                .OrderBy(item => item.Version)
                .ToArray()
        );
    }
}

internal sealed record RegisteredEvent(string Value) : IDomainEvent;

[JsonSerializable(typeof(RegisteredEvent))]
internal sealed partial class EventSourcingJsonContext : JsonSerializerContext;