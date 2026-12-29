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
using Carcass.Data.Core.Audit;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.Extensions;
using Carcass.Data.Core.Inbox;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Specifications;
using Carcass.Data.Core.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Data.Core.UnitTests;

public sealed class DataCoreTests
{
    [Fact]
    public void GivenSpecification_WhenApplied_ThenShouldFilterOrderAndPage()
    {
        // Arrange
        int[] values = [5, 1, 4, 2, 3];
        Specification<int> specification = new Specification<int>()
            .Where(value => value > 1)
            .OrderByDesc(value => value)
            .Page(1, 2);

        // Act
        int[] result = values.AsQueryable().ApplySpecification(specification).ToArray();

        // Assert
        result.ShouldBe([4, 3]);
    }

    [Fact]
    public async Task GivenOutboxProcessor_WhenHandlerFails_ThenShouldScheduleRetryAndProcessLater()
    {
        // Arrange
        InMemoryOutboxStore outbox = new();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        OutboxProcessor processor = new(outbox, timeProvider);
        await outbox.AddAsync(new OutboxMessage { Type = "test", Payload = "fail", OccurredAt = timeProvider.UtcNow.UtcDateTime });
        int attempts = 0;

        // Act & Assert
        int firstProcessed = await processor.ProcessBatchAsync(
            10,
            (_, _) =>
            {
                attempts++;
                if (attempts == 1)
                    throw new InvalidOperationException("retry");
                return Task.CompletedTask;
            },
            TimeSpan.FromMinutes(1)
        );
        firstProcessed.ShouldBe(0);
        IReadOnlyList<OutboxMessage> pending = await outbox.GetPendingAsync(10, timeProvider.UtcNow.UtcDateTime);
        pending.ShouldBeEmpty();

        timeProvider.UtcNow = timeProvider.UtcNow.AddMinutes(1);
        int secondProcessed = await processor.ProcessBatchAsync(10, (_, _) =>
        {
            attempts++;
            return Task.CompletedTask;
        });
        secondProcessed.ShouldBe(1);
        (await outbox.GetPendingAsync(10, timeProvider.UtcNow.UtcDateTime)).ShouldBeEmpty();
        attempts.ShouldBe(2);
    }

    [Fact]
    public async Task GivenInMemoryOutbox_WhenClaiming_ThenShouldLeaseOnceAndReclaimAfterExpiry()
    {
        // Arrange
        InMemoryOutboxStore outbox = new();
        DateTime occurredAt = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        OutboxMessage message = new() { Type = "test", Payload = "payload", OccurredAt = occurredAt };
        await outbox.AddAsync(message);

        // Act
        IReadOnlyList<OutboxMessage> first = await outbox.ClaimPendingAsync(
            10,
            occurredAt,
            "worker-1",
            TimeSpan.FromMinutes(1),
            5
        );
        IReadOnlyList<OutboxMessage> concurrent = await outbox.ClaimPendingAsync(
            10,
            occurredAt,
            "worker-2",
            TimeSpan.FromMinutes(1),
            5
        );
        IReadOnlyList<OutboxMessage> reclaimed = await outbox.ClaimPendingAsync(
            10,
            occurredAt.AddMinutes(2),
            "worker-2",
            TimeSpan.FromMinutes(1),
            5
        );

        // Assert
        first.ShouldHaveSingleItem().LockOwner.ShouldBe("worker-1");
        concurrent.ShouldBeEmpty();
        reclaimed.ShouldHaveSingleItem().LockOwner.ShouldBe("worker-2");
    }

    [Fact]
    public async Task GivenOutboxProcessor_WhenAttemptsAreExhausted_ThenShouldDeadLetterMessage()
    {
        // Arrange
        InMemoryOutboxStore outbox = new();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        OutboxProcessingOptions options = new()
        {
            MaxAttempts = 2,
            LockDuration = TimeSpan.FromMinutes(1),
            RetryDelay = TimeSpan.FromMinutes(1)
        };
        OutboxProcessor processor = new(outbox, timeProvider, options);
        OutboxMessage message = new()
        {
            Type = "test",
            Payload = "fail",
            OccurredAt = timeProvider.UtcNow.UtcDateTime
        };
        await outbox.AddAsync(message);
        int attempts = 0;
        Task Handler(OutboxMessage _, CancellationToken __)
        {
            attempts++;
            throw new InvalidOperationException("boom");
        }

        // Act
        int firstProcessed = await processor.ProcessBatchAsync(10, Handler);
        timeProvider.UtcNow = timeProvider.UtcNow.AddMinutes(1);
        int secondProcessed = await processor.ProcessBatchAsync(10, Handler);
        timeProvider.UtcNow = timeProvider.UtcNow.AddHours(1);
        int thirdProcessed = await processor.ProcessBatchAsync(10, Handler);

        // Assert
        firstProcessed.ShouldBe(0);
        secondProcessed.ShouldBe(0);
        thirdProcessed.ShouldBe(0);
        attempts.ShouldBe(2);
        message.Attempts.ShouldBe(2);
        message.DeadLetteredAt.ShouldNotBeNull();
        message.NextAttemptAt.ShouldBeNull();
        (await outbox.GetPendingAsync(10, timeProvider.UtcNow.UtcDateTime)).ShouldBeEmpty();
        (await outbox.ClaimPendingAsync(
            10,
            timeProvider.UtcNow.UtcDateTime,
            "worker",
            TimeSpan.FromMinutes(1),
            2
        )).ShouldBeEmpty();
    }

    [Fact]
    public async Task GivenInMemoryInbox_WhenProcessingDuplicateAndFailedMessages_ThenShouldBeIdempotent()
    {
        // Arrange
        InMemoryInboxStore inbox = new();

        // Act & Assert
        (await inbox.TryBeginProcessingAsync("message-1", "tenant-a")).ShouldBeTrue();
        (await inbox.TryBeginProcessingAsync("message-1", "tenant-a")).ShouldBeFalse();
        await inbox.MarkProcessedAsync("message-1");
        (await inbox.TryBeginProcessingAsync("message-1", "tenant-a")).ShouldBeFalse();

        (await inbox.TryBeginProcessingAsync("message-2", "tenant-a")).ShouldBeTrue();
        await inbox.MarkFailedAsync("message-2");
        (await inbox.TryBeginProcessingAsync("message-2", "tenant-a")).ShouldBeTrue();
    }

    [Fact]
    public async Task GivenOutboxAndInbox_WhenDeliveryFailsAndRetries_ThenShouldProcessOnce()
    {
        // Arrange
        InMemoryOutboxStore outbox = new();
        InMemoryInboxStore inbox = new();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        OutboxProcessor processor = new(outbox, timeProvider);
        OutboxMessage message = new()
        {
            Type = "test",
            Payload = "payload",
            TenantId = "tenant-a",
            OccurredAt = timeProvider.UtcNow.UtcDateTime
        };
        await outbox.AddAsync(message);
        int attempts = 0;
        async Task HandleAsync(OutboxMessage current, CancellationToken cancellationToken)
        {
            string messageId = current.Id.ToString("N");
            if (!await inbox.TryBeginProcessingAsync(messageId, current.TenantId, cancellationToken))
                return;
            try
            {
                attempts++;
                if (attempts == 1)
                    throw new InvalidOperationException("retry");
                await inbox.MarkProcessedAsync(messageId, cancellationToken);
            }
            catch
            {
                await inbox.MarkFailedAsync(messageId, cancellationToken);
                throw;
            }
        }

        // Act
        int firstProcessed = await processor.ProcessBatchAsync(
            10,
            HandleAsync,
            TimeSpan.FromMinutes(1),
            CancellationToken.None
        );
        timeProvider.UtcNow = timeProvider.UtcNow.AddMinutes(1);
        int secondProcessed = await processor.ProcessBatchAsync(10, HandleAsync, cancellationToken: CancellationToken.None);

        // Assert
        firstProcessed.ShouldBe(0);
        secondProcessed.ShouldBe(1);
        attempts.ShouldBe(2);
        (await outbox.GetPendingAsync(10, timeProvider.UtcNow.UtcDateTime)).ShouldBeEmpty();
        (await inbox.TryBeginProcessingAsync(message.Id.ToString("N"), message.TenantId)).ShouldBeFalse();
    }

    [Fact]
    public void GivenAggregate_WhenEventsApplied_ThenShouldTrackVersionAndHistory()
    {
        // Arrange
        TestAggregate aggregate = new() { Id = Guid.NewGuid() };

        // Act
        aggregate.Apply(new TestEvent("first"));
        aggregate.Apply(new TestEvent("second"));

        // Assert
        aggregate.Version.ShouldBe(1);
        aggregate.DomainEvents.Count.ShouldBe(2);
        aggregate.Value.ShouldBe("second");
        aggregate.ClearDomainEvents();
        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public async Task GivenEventSourcedRepository_WhenSavingAndLoading_ThenShouldRoundTripAggregate()
    {
        // Arrange
        InMemoryEventStore eventStore = new();
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        DomainEventTypeRegistry eventTypeRegistry = new();
        eventTypeRegistry.Register<TestEvent>("tests.test-event");
        EventSourcedAggregateRepository repository = new(eventStore, serializationProvider, eventTypeRegistry);
        TestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new TestEvent("first"));
        aggregate.Apply(new TestEvent("second"));

        // Act
        await repository.SaveAggregateAsync(aggregate);
        TestAggregate loaded = await repository.LoadAggregateAsync<TestAggregate>(aggregate.Id);

        // Assert
        loaded.Id.ShouldBe(aggregate.Id);
        loaded.Version.ShouldBe(1);
        loaded.Value.ShouldBe("second");
        loaded.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void GivenAuditRedactor_WhenPropertyIsSensitive_ThenShouldRedactOnlyWhenEnabled()
    {
        // Arrange
        AuditValueRedactor redactor = new();

        // Act & Assert
        redactor.IsSensitive("PasswordHash").ShouldBeTrue();
        redactor.Redact("PasswordHash", "secret").ShouldBe("[REDACTED]");
        redactor.Redact("Name", "value").ShouldBe("value");
        AuditValueRedactor disabled = new(new AuditRedactionOptions { Enabled = false });
        disabled.Redact("Password", "secret").ShouldBe("secret");
    }

    [Fact]
    public void GivenDataRegistrations_WhenAdded_ThenShouldUseExpectedLifetimes()
    {
        // Arrange
        ServiceCollection services = new();

        // Act
        services.AddCarcassInMemoryOutboxStore();
        services.AddCarcassInMemoryInboxStore();
        services.AddCarcassTenantDataOptionsProvider(tenantId =>
            TenantDataOptions.Create(tenantId, TenantIsolationMode.SharedDatabase, "DataSource=:memory:")
        );

        // Assert
        services.Single(descriptor => descriptor.ServiceType == typeof(Carcass.Data.Core.Outbox.Abstracts.IOutboxStore))
            .Lifetime.ShouldBe(ServiceLifetime.Singleton);
        services.Single(descriptor => descriptor.ServiceType == typeof(Carcass.Data.Core.Inbox.Abstracts.IInboxStore))
            .Lifetime.ShouldBe(ServiceLifetime.Singleton);
        services.Single(descriptor => descriptor.ServiceType == typeof(Carcass.Data.Core.Tenancy.Abstracts.ITenantDataOptionsProvider))
            .Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    private sealed class TestAggregate : Aggregate
    {
        public string? Value { get; private set; }

        protected override void When(IDomainEvent @event)
        {
            if (@event is TestEvent testEvent)
                Value = testEvent.Value;
        }
    }

    private sealed record TestEvent(string Value) : IDomainEvent;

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
            long current = _events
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
                _events.Add(storedEvent);
            }

            return Task.FromResult(version);
        }

        public Task<IReadOnlyList<StoredEvent>> LoadEventsAsync(
            string aggregateType,
            Guid aggregateId,
            long fromVersion = 0,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<IReadOnlyList<StoredEvent>>(
            _events
                .Where(item => item.AggregateType == aggregateType &&
                               item.AggregateId == aggregateId &&
                               item.Version >= fromVersion)
                .OrderBy(item => item.Version)
                .ToArray()
        );
    }
}