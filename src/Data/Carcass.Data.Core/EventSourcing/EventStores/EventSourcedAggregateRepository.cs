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

using System.Collections.ObjectModel;
using System.Diagnostics;
using Carcass.Core;
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Data.Core.Diagnostics;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;
using Carcass.Data.Core.EventSourcing.Aggregates.Repositories.Abstracts;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.EventSourcing.Snapshotting;
using Carcass.Data.Core.EventSourcing.Snapshotting.Abstracts;
using Carcass.Data.Core.EventSourcing.Snapshotting.Repositories.Abstracts;

namespace Carcass.Data.Core.EventSourcing.EventStores;

/// <summary>
///     An aggregate repository backed by an event store and optional snapshot repository.
/// </summary>
public sealed class EventSourcedAggregateRepository : IAggregateRepository
{
    private readonly IEventStore _eventStore;
    private readonly ISerializationProvider _serializationProvider;
    private readonly IDomainEventTypeRegistry _eventTypeRegistry;
    private readonly IDomainEventUpgraderDispatcher? _upgraderDispatcher;
    private readonly ISnapshotRepository? _snapshotRepository;
    private readonly EventSourcingOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ITenantIdAccessor? _tenantIdAccessor;
    private readonly IUserIdAccessor? _userIdAccessor;
    private readonly ICorrelationIdAccessor? _correlationIdAccessor;

    /// <summary>
    ///     Creates an event-sourced aggregate repository.
    /// </summary>
    /// <param name="eventStore">The event store.</param>
    /// <param name="serializationProvider">The serialization provider.</param>
    /// <param name="eventTypeRegistry">The explicit domain event type registry.</param>
    /// <param name="upgraderDispatcher">The optional domain event upgrader dispatcher.</param>
    /// <param name="snapshotRepository">The optional snapshot repository.</param>
    /// <param name="options">The optional event-sourcing options.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    /// <param name="tenantIdAccessor">The optional tenant identifier accessor.</param>
    /// <param name="userIdAccessor">The optional user identifier accessor.</param>
    /// <param name="correlationIdAccessor">The optional correlation identifier accessor.</param>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
    public EventSourcedAggregateRepository(
        IEventStore eventStore,
        ISerializationProvider serializationProvider,
        IDomainEventTypeRegistry eventTypeRegistry,
        IDomainEventUpgraderDispatcher? upgraderDispatcher = null,
        ISnapshotRepository? snapshotRepository = null,
        EventSourcingOptions? options = null,
        TimeProvider? timeProvider = null,
        ITenantIdAccessor? tenantIdAccessor = null,
        IUserIdAccessor? userIdAccessor = null,
        ICorrelationIdAccessor? correlationIdAccessor = null
    )
    {
        ArgumentVerifier.NotNull(eventStore);
        ArgumentVerifier.NotNull(serializationProvider);
        ArgumentVerifier.NotNull(eventTypeRegistry);

        _eventStore = eventStore;
        _serializationProvider = serializationProvider;
        _eventTypeRegistry = eventTypeRegistry;
        _upgraderDispatcher = upgraderDispatcher;
        _snapshotRepository = snapshotRepository;
        _options = options ?? new EventSourcingOptions();
        _timeProvider = timeProvider ?? TimeProvider.System;
        _tenantIdAccessor = tenantIdAccessor;
        _userIdAccessor = userIdAccessor;
        _correlationIdAccessor = correlationIdAccessor;
    }

    /// <summary>
    ///     Loads an aggregate from its snapshot and event stream.
    /// </summary>
    /// <typeparam name="TAggregate">The aggregate type.</typeparam>
    /// <param name="aggregateId">The aggregate identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The reconstructed aggregate.</returns>
    public async Task<TAggregate> LoadAggregateAsync<TAggregate>(
        Guid aggregateId,
        CancellationToken cancellationToken = default
    ) where TAggregate : Aggregate, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotDefault(aggregateId);

        string aggregateKey = GetAggregateKey<TAggregate>(aggregateId);
        TAggregate aggregate = new() { Id = aggregateId };
        long fromVersion = 0;
        if (_snapshotRepository is not null &&
            _options.SnapshotPolicy.Kind != SnapshotPolicyKind.Disabled)
        {
            ISnapshot? snapshot = await _snapshotRepository.LoadSnapshotAsync(aggregateKey, cancellationToken);
            if (snapshot is not null)
            {
                ValidateSnapshot(snapshot, aggregateKey);
                TAggregate restored = _serializationProvider.TryDeserialize<TAggregate>(snapshot.Payload!)
                                      ?? throw new InvalidOperationException(
                                          $"Snapshot payload for aggregate '{aggregateKey}' could not be deserialized as '{typeof(TAggregate).FullName}'."
                                      );
                restored.Id = aggregateId;
                aggregate = restored;
                fromVersion = snapshot.AggregateSchemaVersion + 1;
            }
        }

        IReadOnlyList<StoredEvent> storedEvents = await _eventStore.LoadEventsAsync(
            typeof(TAggregate).Name,
            aggregateId,
            fromVersion,
            cancellationToken
        );
        List<IDomainEvent> events = [];
        long version = aggregate.Version;
        long expectedVersion = fromVersion;
        foreach (StoredEvent storedEvent in storedEvents)
        {
            if (storedEvent.Version != expectedVersion)
                throw new InvalidOperationException(
                    $"Event stream version {storedEvent.Version} for aggregate '{typeof(TAggregate).Name}' ({aggregateId}) does not continue from expected version {expectedVersion}."
                );

            IDomainEvent domainEvent = DeserializeAndUpgrade(storedEvent);
            events.Add(domainEvent);
            version = Math.Max(version, storedEvent.Version);
            expectedVersion++;
        }

        if (events.Count > 0)
            aggregate.Load(version, events);

        return aggregate;
    }

    /// <summary>
    ///     Saves uncommitted aggregate events and applies the configured snapshot policy.
    /// </summary>
    /// <typeparam name="TAggregate">The aggregate type.</typeparam>
    /// <param name="aggregate">The aggregate.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task SaveAggregateAsync<TAggregate>(
        TAggregate aggregate,
        CancellationToken cancellationToken = default
    ) where TAggregate : Aggregate, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(aggregate);
        ArgumentVerifier.NotDefault(aggregate.Id);

        ReadOnlyCollection<IDomainEvent> pendingEvents = aggregate.DomainEvents;
        int pendingEventCount = pendingEvents.Count;
        if (pendingEventCount == 0)
            return;

        long expectedVersion = aggregate.Version - pendingEventCount;
        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTime occurredAt = now.UtcDateTime;
        string? tenantId = _tenantIdAccessor?.TryGetTenantId();
        string? userId = _userIdAccessor?.TryGetUserId();
        string? correlationId = _correlationIdAccessor?.TryGetCorrelationId();
        List<StoredEvent> storedEvents = [];
        long nextVersion = expectedVersion + 1;
        foreach (IDomainEvent pendingEvent in pendingEvents)
        {
            DomainEventTypeRegistration registration = _eventTypeRegistry.GetRegistration(pendingEvent.GetType());
            string payload;
            try
            {
                payload = registration.Serialize(_serializationProvider, pendingEvent);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Failed to serialize domain event '{registration.EventName}' for aggregate '{typeof(TAggregate).Name}' ({aggregate.Id}).",
                    exception
                );
            }

            storedEvents.Add(
                new StoredEvent
                {
                    EventId = Guid.CreateVersion7(now),
                    AggregateType = typeof(TAggregate).Name,
                    AggregateId = aggregate.Id,
                    Version = nextVersion++,
                    EventType = registration.EventName,
                    Payload = payload,
                    OccurredAt = occurredAt,
                    TenantId = tenantId,
                    UserId = userId,
                    CorrelationId = correlationId
                }
            );
        }

        string aggregateType = typeof(TAggregate).Name;
        long started = Stopwatch.GetTimestamp();
        using Activity? activity = CarcassDataTelemetry.ActivitySource.StartActivity("event-store.append");
        activity?.SetTag(CarcassDataTelemetry.AggregateTypeTag, aggregateType);
        if (!string.IsNullOrWhiteSpace(tenantId))
            activity?.SetTag(CarcassDataTelemetry.TenantIdTag, tenantId);
        if (!string.IsNullOrWhiteSpace(correlationId))
            activity?.SetTag(CarcassDataTelemetry.CorrelationIdTag, correlationId);
        try
        {
            await _eventStore.AppendEventsAsync(
                aggregateType,
                aggregate.Id,
                expectedVersion,
                storedEvents,
                cancellationToken
            );
            CarcassDataTelemetry.EventsAppended.Add(
                storedEvents.Count,
                new KeyValuePair<string, object?>(CarcassDataTelemetry.AggregateTypeTag, aggregateType)
            );
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception exception)
        {
            CarcassDataTelemetry.EventAppendFailures.Add(
                1,
                new KeyValuePair<string, object?>(CarcassDataTelemetry.AggregateTypeTag, aggregateType)
            );
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
        finally
        {
            CarcassDataTelemetry.EventAppendDuration.Record(
                Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                new KeyValuePair<string, object?>(CarcassDataTelemetry.AggregateTypeTag, aggregateType)
            );
        }

        aggregate.ClearDomainEvents();

        if (_snapshotRepository is not null &&
            _options.SnapshotPolicy.ShouldCreateSnapshot(aggregate.Version, pendingEventCount))
            await SaveSnapshotCoreAsync(aggregate, cancellationToken);
    }

    /// <summary>
    ///     Writes an aggregate snapshot explicitly when snapshots are enabled.
    /// </summary>
    /// <typeparam name="TAggregate">The aggregate type.</typeparam>
    /// <param name="aggregate">The aggregate to snapshot.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when snapshots are disabled or no snapshot repository is configured.
    /// </exception>
    public async Task SaveSnapshotAsync<TAggregate>(
        TAggregate aggregate,
        CancellationToken cancellationToken = default
    ) where TAggregate : Aggregate, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(aggregate);
        ArgumentVerifier.NotDefault(aggregate.Id);

        if (_snapshotRepository is null || _options.SnapshotPolicy.Kind == SnapshotPolicyKind.Disabled)
            throw new InvalidOperationException("Snapshots are disabled or no snapshot repository is configured.");

        await SaveSnapshotCoreAsync(aggregate, cancellationToken);
    }

    private IDomainEvent DeserializeAndUpgrade(StoredEvent storedEvent)
    {
        if (!_eventTypeRegistry.TryGetRegistration(storedEvent.EventType, out DomainEventTypeRegistration? registration) ||
            registration is null)
            throw new InvalidOperationException(
                $"Domain event '{storedEvent.EventType}' is not registered for aggregate '{storedEvent.AggregateType}' ({storedEvent.AggregateId})."
            );

        IDomainEvent domainEvent;
        try
        {
            domainEvent = registration.Deserialize(_serializationProvider, storedEvent.Payload);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Failed to deserialize domain event '{storedEvent.EventType}' for aggregate '{storedEvent.AggregateType}' ({storedEvent.AggregateId}).",
                exception
            );
        }

        return _upgraderDispatcher?.DispatchDomainEvent(domainEvent) ?? domainEvent;
    }

    private static void ValidateSnapshot(ISnapshot snapshot, string aggregateKey)
    {
        if (!string.Equals(snapshot.AggregateKey, aggregateKey, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Snapshot aggregate key '{snapshot.AggregateKey}' does not match requested key '{aggregateKey}'."
            );

        if (snapshot.AggregateSchemaVersion < -1)
            throw new InvalidOperationException(
                $"Snapshot version {snapshot.AggregateSchemaVersion} for aggregate '{aggregateKey}' is invalid."
            );

        if (snapshot.TakeSnapshotAfterEventsCount <= 0)
            throw new InvalidOperationException(
                $"Snapshot event interval {snapshot.TakeSnapshotAfterEventsCount} for aggregate '{aggregateKey}' is invalid."
            );

        if (snapshot.Payload is null)
            throw new InvalidOperationException($"Snapshot payload for aggregate '{aggregateKey}' is missing.");
    }

    private async Task SaveSnapshotCoreAsync<TAggregate>(
        TAggregate aggregate,
        CancellationToken cancellationToken
    ) where TAggregate : Aggregate, new()
    {
        long interval = _options.SnapshotPolicy.Kind == SnapshotPolicyKind.Interval
            ? _options.SnapshotPolicy.Interval
            : 1;
        await _snapshotRepository!.SaveSnapshotAsync(
            GetAggregateKey<TAggregate>(aggregate.Id),
            aggregate.Version,
            _serializationProvider.Serialize(aggregate),
            interval,
            cancellationToken
        );
    }

    private static string GetAggregateKey<TAggregate>(Guid aggregateId) where TAggregate : Aggregate =>
        $"{typeof(TAggregate).Name}:{aggregateId:D}";
}