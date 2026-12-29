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
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.EventSourcing.Snapshotting;
using Carcass.Data.Core.EventSourcing.Snapshotting.ResolutionStrategies.Abstracts;
using Carcass.Data.Core.Outbox;
using Carcass.Data.MongoDb.EventStores;
using Carcass.Data.MongoDb.HealthChecks;
using Carcass.Data.MongoDb.Outbox;
using Carcass.Data.MongoDb.Snapshotting.Repositories;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Data.MongoDb.UnitTests;

public sealed class MongoDbEventSourcingTests
{
    [Fact]
    public async Task GivenMongoEventStore_WhenAppendingAndLoading_ThenShouldRoundTripMetadataAndIndexes()
    {
        InMemoryMongoSession session = new();
        MongoDbEventStore store = new(session, new Testing.StaticTenantIdAccessor("tenant-a"));
        Guid aggregateId = Guid.NewGuid();
        Guid eventId = Guid.NewGuid();
        DateTime occurredAt = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);
        await store.AppendEventsAsync(
            "Order",
            aggregateId,
            -1,
            [
                new StoredEvent
                {
                    EventId = eventId,
                    EventType = "orders.event",
                    Payload = "payload",
                    OccurredAt = occurredAt,
                    UserId = "user-1",
                    CorrelationId = "correlation-1"
                }
            ]
        );

        IReadOnlyList<StoredEvent> loaded = await store.LoadEventsAsync("Order", aggregateId);
        EventStreamConcurrencyException conflict = await Should.ThrowAsync<EventStreamConcurrencyException>(() =>
            store.AppendEventsAsync(
                "Order",
                aggregateId,
                -1,
                [new StoredEvent { EventType = "orders.conflict", Payload = "conflict", OccurredAt = occurredAt }]
            )
        );
        await store.EnsureIndexesAsync();

        StoredEvent storedEvent = loaded.ShouldHaveSingleItem();
        storedEvent.EventId.ShouldBe(eventId);
        storedEvent.AggregateType.ShouldBe("Order");
        storedEvent.AggregateId.ShouldBe(aggregateId);
        storedEvent.Version.ShouldBe(0);
        storedEvent.EventType.ShouldBe("orders.event");
        storedEvent.OccurredAt.ShouldBe(occurredAt);
        storedEvent.TenantId.ShouldBe("tenant-a");
        storedEvent.UserId.ShouldBe("user-1");
        storedEvent.CorrelationId.ShouldBe("correlation-1");
        conflict.AggregateType.ShouldBe("Order");
        conflict.AggregateId.ShouldBe(aggregateId);
        conflict.ExpectedVersion.ShouldBe(-1);
        conflict.ActualVersion.ShouldBe(0);
        session.EnsuredIndexes.Count.ShouldBe(2);
        session.EnsuredIndexes.ShouldContain(index => index.Name == "ux_carcass_events_stream_version");
        session.EnsuredIndexes.ShouldContain(index => index.Name == "ux_carcass_events_event_id");
        session.EnsuredIndexes.Single(index => index.Name == "ux_carcass_events_event_id")
            .Keys.ShouldContain("EventId");
    }

    [Fact]
    public async Task GivenMongoEventStoreAndOutboxStore_WhenTransactionCommitsOrRollsBack_ThenShouldPersistAtomically()
    {
        InMemoryMongoSession session = new();
        MongoDbEventStore eventStore = new(session);
        MongoDbOutboxStore outboxStore = new(session);
        Guid aggregateId = Guid.NewGuid();
        DateTime occurredAt = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);

        await session.BeginTransactionAsync();
        await eventStore.AppendEventsAsync(
            "Order",
            aggregateId,
            -1,
            [new StoredEvent { EventType = "orders.event", Payload = "payload", OccurredAt = occurredAt }]
        );
        await outboxStore.AddAsync(
            new OutboxMessage { Type = "orders.notification", Payload = "payload", OccurredAt = occurredAt }
        );
        await session.CommitTransactionAsync();

        (await eventStore.LoadEventsAsync("Order", aggregateId)).Count.ShouldBe(1);
        (await outboxStore.GetPendingAsync(10, occurredAt)).Count.ShouldBe(1);

        await session.BeginTransactionAsync();
        await eventStore.AppendEventsAsync(
            "Order",
            aggregateId,
            0,
            [new StoredEvent { EventType = "orders.event", Payload = "second", OccurredAt = occurredAt }]
        );
        await outboxStore.AddAsync(
            new OutboxMessage { Type = "orders.notification", Payload = "second", OccurredAt = occurredAt }
        );
        await session.RollbackTransactionAsync();

        (await eventStore.LoadEventsAsync("Order", aggregateId)).Count.ShouldBe(1);
        (await outboxStore.GetPendingAsync(10, occurredAt)).Count.ShouldBe(1);

        await session.BeginTransactionAsync();
        await outboxStore.AddAsync(
            new OutboxMessage { Type = "orders.notification", Payload = "third", OccurredAt = occurredAt }
        );
        await Should.ThrowAsync<EventStreamConcurrencyException>(() =>
            eventStore.AppendEventsAsync(
                "Order",
                aggregateId,
                -1,
                [new StoredEvent { EventType = "orders.event", Payload = "conflict", OccurredAt = occurredAt }]
            )
        );
        await session.RollbackTransactionAsync();

        (await eventStore.LoadEventsAsync("Order", aggregateId)).Count.ShouldBe(1);
        (await outboxStore.GetPendingAsync(10, occurredAt)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task GivenMongoEventSourcedRepository_WhenSnapshotPolicyIsExplicit_ThenShouldReplaySnapshotAndTail()
    {
        InMemoryMongoSession session = new();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 4, 5, 6, 7, 8, TimeSpan.Zero));
        Testing.StaticTenantIdAccessor tenantIdAccessor = new("tenant-a");
        MongoDbEventStore eventStore = new(session, tenantIdAccessor);
        MongoDbSnapshotRepository snapshots = new(
            timeProvider,
            session,
            new TestSnapshotNameResolutionStrategy()
        );
        DomainEventTypeRegistry registry = new();
        registry.Register<MongoTestEvent>("tests.mongo-event");
        EventSourcedAggregateRepository repository = new(
            eventStore,
            new SystemTextJsonProvider(new JsonSerializerOptions()),
            registry,
            snapshotRepository: snapshots,
            options: new EventSourcingOptions { SnapshotPolicy = SnapshotPolicy.Explicit },
            timeProvider: timeProvider,
            tenantIdAccessor: tenantIdAccessor
        );
        MongoTestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new MongoTestEvent("first"));

        await repository.SaveAggregateAsync(aggregate);
        await repository.SaveSnapshotAsync(aggregate);
        aggregate.Apply(new MongoTestEvent("second"));
        await repository.SaveAggregateAsync(aggregate);
        MongoTestAggregate loaded = await repository.LoadAggregateAsync<MongoTestAggregate>(aggregate.Id);

        loaded.Value.ShouldBe("second");
        loaded.Version.ShouldBe(1);
    }

    [Fact]
    public async Task GivenMongoEventStore_WhenAccessingAcrossTenants_ThenShouldFilterStreamsAndRejectForeignEvents()
    {
        // Arrange
        InMemoryMongoSession session = new();
        MongoDbEventStore storeA = new(session, new Testing.StaticTenantIdAccessor("tenant-a"));
        Guid aggregateId = Guid.NewGuid();
        DateTime occurredAt = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);
        await storeA.AppendEventsAsync(
            "Order",
            aggregateId,
            -1,
            [new StoredEvent { EventType = "orders.event", Payload = "payload", OccurredAt = occurredAt }]
        );
        MongoDbEventStore storeB = new(session, new Testing.StaticTenantIdAccessor("tenant-b"));

        // Act
        IReadOnlyList<StoredEvent> loaded = await storeB.LoadEventsAsync("Order", aggregateId);
        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            storeB.AppendEventsAsync(
                "Order",
                Guid.NewGuid(),
                -1,
                [
                    new StoredEvent
                    {
                        TenantId = "tenant-a",
                        EventType = "orders.event",
                        Payload = "payload",
                        OccurredAt = occurredAt
                    }
                ]
            )
        );

        // Assert
        loaded.ShouldBeEmpty();
        exception.Message.ShouldContain("tenant-a");
    }

    [Fact]
    public async Task GivenMongoDbStorage_WhenHealthChecked_ThenShouldReportReachableOrUnhealthy()
    {
        IMongoDatabase database = Substitute.For<IMongoDatabase>();
        database.RunCommandAsync(
                Arg.Any<Command<BsonDocument>>(),
                Arg.Any<ReadPreference>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult(new BsonDocument("ok", 1)));
        MongoDbStorageHealthCheck healthyCheck = new(database);
        HealthCheckResult healthy = await healthyCheck.CheckHealthAsync(new HealthCheckContext());

        IMongoDatabase failingDatabase = Substitute.For<IMongoDatabase>();
        failingDatabase.RunCommandAsync(
                Arg.Any<Command<BsonDocument>>(),
                Arg.Any<ReadPreference>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromException<BsonDocument>(new InvalidOperationException("unreachable")));
        MongoDbStorageHealthCheck unhealthyCheck = new(failingDatabase);
        HealthCheckResult unhealthy = await unhealthyCheck.CheckHealthAsync(new HealthCheckContext());

        healthy.Status.ShouldBe(HealthStatus.Healthy);
        unhealthy.Status.ShouldBe(HealthStatus.Unhealthy);
        unhealthy.Exception.ShouldNotBeNull();
    }

    private sealed class TestSnapshotNameResolutionStrategy : ISnapshotNameResolutionStrategy
    {
        public string GetSnapshotName(string aggregateKey) => "snapshots";
    }

    private sealed class MongoTestAggregate : Aggregate
    {
        public string? Value { get; set; }

        protected override void When(IDomainEvent @event)
        {
            if (@event is MongoTestEvent testEvent)
                Value = testEvent.Value;
        }
    }

    private sealed record MongoTestEvent(string Value) : IDomainEvent;
}