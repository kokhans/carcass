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

using Carcass.Core;
using Carcass.Core.Abstracts;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;
using Carcass.Data.Core.EventSourcing.Aggregates.Repositories.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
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
    private readonly ISnapshotRepository? _snapshotRepository;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    ///     Creates an event-sourced aggregate repository.
    /// </summary>
    /// <param name="eventStore">The event store.</param>
    /// <param name="serializationProvider">The serialization provider.</param>
    /// <param name="snapshotRepository">The optional snapshot repository.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
    public EventSourcedAggregateRepository(
        IEventStore eventStore,
        ISerializationProvider serializationProvider,
        ISnapshotRepository? snapshotRepository = null,
        TimeProvider? timeProvider = null
    )
    {
        ArgumentVerifier.NotNull(eventStore, nameof(eventStore));
        ArgumentVerifier.NotNull(serializationProvider, nameof(serializationProvider));

        _eventStore = eventStore;
        _serializationProvider = serializationProvider;
        _snapshotRepository = snapshotRepository;
        _timeProvider = timeProvider ?? TimeProvider.System;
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
        ArgumentVerifier.NotDefault(aggregateId, nameof(aggregateId));

        TAggregate aggregate = new() {Id = aggregateId};
        long fromVersion = 0;
        if (_snapshotRepository is not null)
        {
            ISnapshot? snapshot = await _snapshotRepository.LoadSnapshotAsync(
                GetAggregateKey<TAggregate>(aggregateId),
                cancellationToken
            );
            if (snapshot?.Payload is not null)
            {
                TAggregate? restored = _serializationProvider.TryDeserialize<TAggregate>(snapshot.Payload);
                if (restored is not null)
                {
                    aggregate = restored;
                    aggregate.Id = aggregateId;
                    fromVersion = aggregate.Version + 1;
                }
            }
        }

        IReadOnlyList<StoredEvent> storedEvents = await _eventStore.LoadEventsAsync(
            typeof(TAggregate).Name,
            aggregateId,
            fromVersion,
            cancellationToken
        );
        List<object> events = [];
        long version = aggregate.Version;
        foreach (StoredEvent storedEvent in storedEvents)
        {
            Type eventType = Type.GetType(storedEvent.EventType)
                             ?? throw new InvalidOperationException(
                                 $"Event type '{storedEvent.EventType}' could not be resolved."
                             );
            object domainEvent = _serializationProvider.Deserialize(storedEvent.Payload, eventType);
            events.Add(domainEvent);
            version = Math.Max(version, storedEvent.Version);
        }

        if (events.Count > 0)
            aggregate.Load(version, events);

        return aggregate;
    }

    /// <summary>
    ///     Saves uncommitted aggregate events and optionally creates a snapshot.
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
        ArgumentVerifier.NotNull(aggregate, nameof(aggregate));
        ArgumentVerifier.NotDefault(aggregate.Id, nameof(aggregate));

        System.Collections.ObjectModel.ReadOnlyCollection<object> pendingEvents = aggregate.History;
        if (pendingEvents.Count == 0)
            return;

        long expectedVersion = aggregate.Version - pendingEvents.Count;
        DateTime occurredAt = _timeProvider.GetUtcNow().UtcDateTime;
        List<StoredEvent> storedEvents = [];
        long nextVersion = expectedVersion + 1;
        foreach (object pendingEvent in pendingEvents)
        {
            string eventTypeName = pendingEvent.GetType().AssemblyQualifiedName
                                   ?? pendingEvent.GetType().FullName
                                   ?? pendingEvent.GetType().Name;
            storedEvents.Add(
                new StoredEvent
                {
                    AggregateType = typeof(TAggregate).Name,
                    AggregateId = aggregate.Id,
                    Version = nextVersion++,
                    EventType = eventTypeName,
                    Payload = _serializationProvider.Serialize(pendingEvent),
                    OccurredAt = occurredAt
                }
            );
        }

        await _eventStore.AppendEventsAsync(
            typeof(TAggregate).Name,
            aggregate.Id,
            expectedVersion,
            storedEvents,
            cancellationToken
        );
        aggregate.ClearHistory();

        if (_snapshotRepository is not null)
        {
            await _snapshotRepository.SaveSnapshotAsync(
                GetAggregateKey<TAggregate>(aggregate.Id),
                aggregate.Version,
                _serializationProvider.Serialize(aggregate),
                pendingEvents.Count,
                cancellationToken
            );
        }
    }

    private static string GetAggregateKey<TAggregate>(Guid aggregateId) where TAggregate : Aggregate =>
        $"{typeof(TAggregate).Name}:{aggregateId:D}";
}