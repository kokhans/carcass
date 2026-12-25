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

using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.EventSourcing.Snapshotting.Abstracts;
using Carcass.Data.Core.EventSourcing.Snapshotting.Repositories.Abstracts;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.Data.Core.Sessions.Abstracts;

namespace Carcass.Benchmarks;

internal sealed class BenchmarkEventStore : IEventStore
{
    private readonly Dictionary<(string AggregateType, Guid AggregateId), List<StoredEvent>> _streams = [];

    public Task<long> AppendEventsAsync(
        string aggregateType,
        Guid aggregateId,
        long expectedVersion,
        IReadOnlyCollection<StoredEvent> events,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        List<StoredEvent> stream = GetStream(aggregateType, aggregateId);
        long actualVersion = stream.Count - 1;
        if (actualVersion != expectedVersion)
            throw new EventStreamConcurrencyException(aggregateType, aggregateId, expectedVersion, actualVersion);

        stream.AddRange(events);
        return Task.FromResult(stream[^1].Version);
    }

    public Task<IReadOnlyList<StoredEvent>> LoadEventsAsync(
        string aggregateType,
        Guid aggregateId,
        long fromVersion = 0,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        List<StoredEvent> stream = GetStream(aggregateType, aggregateId);
        IReadOnlyList<StoredEvent> events = stream
            .Where(@event => @event.Version >= fromVersion)
            .OrderBy(@event => @event.Version)
            .ToArray();
        return Task.FromResult(events);
    }

    public void Seed(string aggregateType, Guid aggregateId, StoredEvent storedEvent)
    {
        List<StoredEvent> stream = GetStream(aggregateType, aggregateId);
        stream.Add(storedEvent);
    }

    private List<StoredEvent> GetStream(string aggregateType, Guid aggregateId)
    {
        (string AggregateType, Guid AggregateId) key = (aggregateType, aggregateId);
        if (!_streams.TryGetValue(key, out List<StoredEvent>? stream))
        {
            stream = [];
            _streams.Add(key, stream);
        }

        return stream;
    }
}

internal sealed class BenchmarkSnapshot : ISnapshot
{
    public string AggregateKey { get; set; } = string.Empty;

    public long AggregateSchemaVersion { get; set; }

    public string? Payload { get; set; }

    public DateTime Timestamp { get; set; }

    public long TakeSnapshotAfterEventsCount { get; set; }
}

internal sealed class BenchmarkSnapshotRepository : ISnapshotRepository
{
    private readonly Dictionary<string, ISnapshot> _snapshots = new(StringComparer.Ordinal);

    public Task<ISnapshot?> LoadSnapshotAsync(string aggregateKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _snapshots.TryGetValue(aggregateKey, out ISnapshot? snapshot);
        return Task.FromResult(snapshot);
    }

    public Task SaveSnapshotAsync(
        string aggregateKey,
        long aggregateSchemaVersion,
        string? payload,
        long takeSnapshotAfterEventsCount,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        _snapshots[aggregateKey] = new BenchmarkSnapshot
        {
            AggregateKey = aggregateKey,
            AggregateSchemaVersion = aggregateSchemaVersion,
            Payload = payload,
            Timestamp = DateTime.UtcNow,
            TakeSnapshotAfterEventsCount = takeSnapshotAfterEventsCount
        };
        return Task.CompletedTask;
    }
}

internal sealed class BenchmarkUpgrader : IDomainEventUpgrader
{
    public IDomainEvent UpgradeDomainEvent(IDomainEvent domainEvent) =>
        domainEvent is CounterIncrementedV1 legacy
            ? new CounterIncrementedV2(legacy.Amount)
            : domainEvent;
}

internal sealed class BenchmarkUpgraderFactory : IDomainEventUpgraderFactory
{
    private readonly BenchmarkUpgrader _upgrader = new();

    public IDomainEventUpgrader? GetDomainEventUpgrader(Type domainEventType) =>
        domainEventType == typeof(CounterIncrementedV1) ? _upgrader : null;
}

internal sealed class BenchmarkTransactionalSession : ITransactionalSession<Guid>
{
    private bool _hasActiveTransaction;
    private Guid _transactionId;

    public Guid TransactionId => _transactionId;

    public bool HasActiveTransaction => _hasActiveTransaction;

    public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_hasActiveTransaction)
            throw new InvalidOperationException("A transaction is already active.");

        _transactionId = Guid.NewGuid();
        _hasActiveTransaction = true;
        return Task.CompletedTask;
    }

    public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_hasActiveTransaction)
            throw new InvalidOperationException("No active transaction to commit.");

        _hasActiveTransaction = false;
        _transactionId = Guid.Empty;
        return Task.CompletedTask;
    }

    public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_hasActiveTransaction)
            throw new InvalidOperationException("No active transaction to roll back.");

        _hasActiveTransaction = false;
        _transactionId = Guid.Empty;
        return Task.CompletedTask;
    }
}

internal sealed class BenchmarkOutboxStore : IOutboxStore
{
    private readonly List<OutboxMessage> _messages = [];

    public Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _messages.Add(message);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(
        int batchSize,
        DateTime utcNow,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<OutboxMessage> pending = _messages
            .Where(message => message.ProcessedAt is null &&
                              (message.NextAttemptAt is null || message.NextAttemptAt <= utcNow))
            .OrderBy(message => message.OccurredAt)
            .Take(batchSize)
            .ToArray();
        return Task.FromResult(pending);
    }

    public Task MarkProcessedAsync(Guid id, DateTime processedAt, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _messages.RemoveAll(message => message.Id == id);
        return Task.CompletedTask;
    }

    public Task MarkFailedAsync(
        Guid id,
        string error,
        DateTime nextAttemptAt,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        OutboxMessage? message = _messages.FirstOrDefault(candidate => candidate.Id == id);
        if (message is not null)
        {
            message.Attempts++;
            message.LastError = error;
            message.NextAttemptAt = nextAttemptAt;
        }

        return Task.CompletedTask;
    }
}