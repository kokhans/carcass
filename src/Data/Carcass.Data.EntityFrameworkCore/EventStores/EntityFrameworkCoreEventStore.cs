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
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.EntityFrameworkCore.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Carcass.Data.EntityFrameworkCore.EventStores;

/// <summary>
///     Entity Framework Core event store with optimistic concurrency.
/// </summary>
/// <typeparam name="TDbContext">The DbContext type.</typeparam>
public sealed class EntityFrameworkCoreEventStore<TDbContext> : IEventStore where TDbContext : DbContext
{
    private readonly TDbContext _dbContext;
    private readonly ITenantIdAccessor? _tenantIdAccessor;
    private readonly IUserIdAccessor? _userIdAccessor;
    private readonly ICorrelationIdAccessor? _correlationIdAccessor;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    ///     Creates an Entity Framework Core event store.
    /// </summary>
    /// <param name="dbContext">The DbContext.</param>
    /// <param name="tenantIdAccessor">The optional ambient tenant identifier accessor.</param>
    /// <param name="userIdAccessor">The optional ambient user identifier accessor.</param>
    /// <param name="correlationIdAccessor">The optional ambient correlation identifier accessor.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dbContext" /> is null.</exception>
    public EntityFrameworkCoreEventStore(
        TDbContext dbContext,
        ITenantIdAccessor? tenantIdAccessor = null,
        IUserIdAccessor? userIdAccessor = null,
        ICorrelationIdAccessor? correlationIdAccessor = null,
        TimeProvider? timeProvider = null
    )
    {
        ArgumentVerifier.NotNull(dbContext);

        _dbContext = dbContext;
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

        (bool isTenantScoped, string? tenantId) = GetTenantScope();
        DbSet<EventRecord> eventRecords = _dbContext.Set<EventRecord>();
        IQueryable<EventRecord> streamRecords = ApplyTenantFilter(
            eventRecords.Where(record => record.AggregateType == aggregateType && record.AggregateId == aggregateId),
            isTenantScoped,
            tenantId
        );
        long? currentVersion = await streamRecords.MaxAsync(
            record => (long?) record.Version,
            cancellationToken
        );
        if ((currentVersion ?? -1) != expectedVersion)
            throw new EventStreamConcurrencyException(
                aggregateType,
                aggregateId,
                expectedVersion,
                currentVersion ?? -1
            );

        string? userId = _userIdAccessor?.TryGetUserId();
        string? correlationId = _correlationIdAccessor?.TryGetCorrelationId();
        long version = expectedVersion;
        foreach (StoredEvent storedEvent in events.OrderBy(item => item.Version))
        {
            version++;
            storedEvent.AggregateType = aggregateType;
            storedEvent.AggregateId = aggregateId;
            storedEvent.Version = version;
            if (isTenantScoped)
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
            eventRecords.Add(
                new EventRecord
                {
                    EventId = storedEvent.EventId == Guid.Empty ? Guid.NewGuid() : storedEvent.EventId,
                    AggregateType = storedEvent.AggregateType,
                    AggregateId = storedEvent.AggregateId,
                    Version = storedEvent.Version,
                    EventType = storedEvent.EventType,
                    Payload = storedEvent.Payload,
                    OccurredAt = storedEvent.OccurredAt,
                    TenantId = storedEvent.TenantId,
                    UserId = storedEvent.UserId,
                    CorrelationId = storedEvent.CorrelationId
                }
            );
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            long? actualVersion = null;
            try
            {
                IQueryable<EventRecord> conflictRecords = ApplyTenantFilter(
                    eventRecords
                        .AsNoTracking()
                        .Where(record => record.AggregateType == aggregateType && record.AggregateId == aggregateId),
                    isTenantScoped,
                    tenantId
                );
                actualVersion = await conflictRecords.MaxAsync(
                    record => (long?) record.Version,
                    cancellationToken
                );
            }
            catch
            {
                // Keep the conflict details when the follow-up query cannot observe the stream.
            }

            throw new EventStreamConcurrencyException(
                aggregateType,
                aggregateId,
                expectedVersion,
                actualVersion ?? -1,
                exception
            );
        }

        return version;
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
        (bool isTenantScoped, string? tenantId) = GetTenantScope();
        IQueryable<EventRecord> query = ApplyTenantFilter(
            _dbContext.Set<EventRecord>()
                .AsNoTracking()
                .Where(record => record.AggregateType == aggregateType &&
                                 record.AggregateId == aggregateId &&
                                 record.Version >= fromVersion),
            isTenantScoped,
            tenantId
        );
        return await query
            .OrderBy(record => record.Version)
            .Select(record => new StoredEvent
            {
                EventId = record.EventId,
                AggregateType = record.AggregateType,
                AggregateId = record.AggregateId,
                Version = record.Version,
                EventType = record.EventType,
                Payload = record.Payload,
                OccurredAt = record.OccurredAt,
                TenantId = record.TenantId,
                UserId = record.UserId,
                CorrelationId = record.CorrelationId
            }
            )
            .ToListAsync(cancellationToken);
    }

    private (bool IsScoped, string? TenantId) GetTenantScope()
    {
        if (_tenantIdAccessor is not null)
            return (true, _tenantIdAccessor.TryGetTenantId());
        if (_dbContext is ITenantDbContext tenantDbContext &&
            !string.IsNullOrWhiteSpace(tenantDbContext.CurrentTenantId))
            return (true, tenantDbContext.CurrentTenantId);
        return (false, null);
    }

    private static IQueryable<EventRecord> ApplyTenantFilter(
        IQueryable<EventRecord> query,
        bool isTenantScoped,
        string? tenantId
    ) => isTenantScoped ? query.Where(record => record.TenantId == tenantId) : query;
}