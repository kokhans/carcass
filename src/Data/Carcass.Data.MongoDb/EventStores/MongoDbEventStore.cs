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

using System.Collections.Concurrent;
using Carcass.Core;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.MongoDb.Sessions.Abstracts;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Carcass.Data.MongoDb.EventStores;

/// <summary>
///     MongoDB event store with optimistic concurrency.
/// </summary>
public sealed class MongoDbEventStore : IEventStore
{
    private const string CollectionName = "carcass_events";
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> StreamLocks = new();

    private readonly IMongoDbSession _mongoDbSession;
    private readonly ITenantIdAccessor? _tenantIdAccessor;
    private readonly IUserIdAccessor? _userIdAccessor;
    private readonly ICorrelationIdAccessor? _correlationIdAccessor;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    ///     Creates a MongoDB event store.
    /// </summary>
    /// <param name="mongoDbSession">The MongoDB session.</param>
    /// <param name="tenantIdAccessor">The optional tenant identifier accessor.</param>
    /// <param name="userIdAccessor">The optional user identifier accessor.</param>
    /// <param name="correlationIdAccessor">The optional correlation identifier accessor.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="mongoDbSession" /> is null.</exception>
    public MongoDbEventStore(
        IMongoDbSession mongoDbSession,
        ITenantIdAccessor? tenantIdAccessor = null,
        IUserIdAccessor? userIdAccessor = null,
        ICorrelationIdAccessor? correlationIdAccessor = null,
        TimeProvider? timeProvider = null
    )
    {
        ArgumentVerifier.NotNull(mongoDbSession);

        _mongoDbSession = mongoDbSession;
        _tenantIdAccessor = tenantIdAccessor;
        _userIdAccessor = userIdAccessor;
        _correlationIdAccessor = correlationIdAccessor;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    ///     Appends events to an aggregate stream when the expected version matches.
    /// </summary>
    /// <param name="aggregateType">The aggregate type name.</param>
    /// <param name="aggregateId">The aggregate identifier.</param>
    /// <param name="expectedVersion">The expected current version.</param>
    /// <param name="events">The events to append.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The last appended version.</returns>
    public async Task<long> AppendEventsAsync(
        string aggregateType,
        Guid aggregateId,
        long expectedVersion,
        IReadOnlyCollection<StoredEvent> events,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(aggregateType);
        ArgumentVerifier.NotDefault(aggregateId);
        ArgumentVerifier.NotNull(events);

        if (events.Count == 0)
            return expectedVersion;

        string lockKey = $"{aggregateType}:{aggregateId:D}";
        SemaphoreSlim streamLock = StreamLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));
        await streamLock.WaitAsync(cancellationToken);
        try
        {
            string? tenantId = _tenantIdAccessor?.TryGetTenantId();
            string? userId = _userIdAccessor?.TryGetUserId();
            string? correlationId = _correlationIdAccessor?.TryGetCorrelationId();
            IList<EventDocument> existing = await QueryEventsAsync(aggregateType, aggregateId, tenantId, cancellationToken);
            long currentVersion = existing.Count == 0 ? -1 : existing.Max(document => document.Version);
            if (currentVersion != expectedVersion)
                throw new EventStreamConcurrencyException(
                    aggregateType,
                    aggregateId,
                    expectedVersion,
                    currentVersion
                );

            long version = expectedVersion;
            foreach (StoredEvent storedEvent in events.OrderBy(item => item.Version))
            {
                version++;
                if (_tenantIdAccessor is not null)
                {
                    if (storedEvent.TenantId is not null &&
                        !string.Equals(storedEvent.TenantId, tenantId, StringComparison.Ordinal))
                        throw new InvalidOperationException(
                            $"Cannot append event for tenant '{storedEvent.TenantId}' while tenant '{tenantId}' is active."
                        );
                    storedEvent.TenantId = tenantId;
                }

                storedEvent.UserId ??= userId;
                storedEvent.CorrelationId ??= correlationId;
                if (storedEvent.OccurredAt == default)
                    storedEvent.OccurredAt = _timeProvider.GetUtcNow().UtcDateTime;
                await _mongoDbSession.CreateAsync(
                    CollectionName,
                    new EventDocument
                    {
                        Id = ObjectId.GenerateNewId(),
                        EventId = storedEvent.EventId == Guid.Empty ? Guid.NewGuid() : storedEvent.EventId,
                        AggregateType = aggregateType,
                        AggregateId = aggregateId,
                        Version = version,
                        EventType = storedEvent.EventType,
                        Payload = storedEvent.Payload,
                        OccurredAt = storedEvent.OccurredAt,
                        TenantId = storedEvent.TenantId,
                        UserId = storedEvent.UserId,
                        CorrelationId = storedEvent.CorrelationId
                    },
                    cancellationToken
                );
            }

            return version;
        }
        finally
        {
            streamLock.Release();
        }
    }

    /// <summary>
    ///     Ensures indexes required by aggregate history reads.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        await _mongoDbSession.EnsureIndexAsync(
            CollectionName,
            Builders<EventDocument>.IndexKeys
                .Ascending(document => document.AggregateType)
                .Ascending(document => document.AggregateId)
                .Ascending(document => document.Version),
            new CreateIndexOptions
            {
                Name = "ux_carcass_events_stream_version",
                Unique = true
            },
            cancellationToken
        );
        await _mongoDbSession.EnsureIndexAsync(
            CollectionName,
            Builders<EventDocument>.IndexKeys.Ascending(document => document.EventId),
            new CreateIndexOptions
            {
                Name = "ux_carcass_events_event_id",
                Unique = true
            },
            cancellationToken
        );
    }

    /// <summary>
    ///     Loads events for an aggregate stream starting at a version.
    /// </summary>
    /// <param name="aggregateType">The aggregate type name.</param>
    /// <param name="aggregateId">The aggregate identifier.</param>
    /// <param name="fromVersion">The inclusive starting version.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The ordered stored events.</returns>
    public async Task<IReadOnlyList<StoredEvent>> LoadEventsAsync(
        string aggregateType,
        Guid aggregateId,
        long fromVersion = 0,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(aggregateType);
        ArgumentVerifier.NotDefault(aggregateId);

        string? tenantId = _tenantIdAccessor?.TryGetTenantId();
        IList<EventDocument> documents = await QueryEventsAsync(aggregateType, aggregateId, tenantId, cancellationToken);
        return documents
            .Where(document => document.Version >= fromVersion)
            .OrderBy(document => document.Version)
            .Select(document => new StoredEvent
            {
                EventId = document.EventId,
                AggregateType = document.AggregateType,
                AggregateId = document.AggregateId,
                Version = document.Version,
                EventType = document.EventType,
                Payload = document.Payload,
                OccurredAt = document.OccurredAt,
                TenantId = document.TenantId,
                UserId = document.UserId,
                CorrelationId = document.CorrelationId
            })
            .ToArray();
    }

    private Task<IList<EventDocument>> QueryEventsAsync(
        string aggregateType,
        Guid aggregateId,
        string? tenantId,
        CancellationToken cancellationToken
    ) => _mongoDbSession.QueryAsync<EventDocument>(
        CollectionName,
        document => document.AggregateType == aggregateType &&
                    document.AggregateId == aggregateId &&
                    document.TenantId == tenantId,
        cancellationToken
    );
}