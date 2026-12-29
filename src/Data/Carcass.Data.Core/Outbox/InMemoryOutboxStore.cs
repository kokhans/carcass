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
using Carcass.Data.Core.Outbox.Abstracts;

namespace Carcass.Data.Core.Outbox;

/// <summary>
///     Thread-safe in-memory outbox store.
/// </summary>
public sealed class InMemoryOutboxStore : IOutboxStore
{
    private readonly ConcurrentDictionary<Guid, OutboxMessage> _messages = new();
    private readonly object _sync = new();

    /// <summary>
    ///     Adds an outbox message.
    /// </summary>
    /// <param name="message">The message to add.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(message);
        if (string.IsNullOrWhiteSpace(message.Type))
            throw new ArgumentException("Outbox message type cannot be empty.", nameof(message));

        _messages.TryAdd(message.Id, message);
        return Task.CompletedTask;
    }

    /// <summary>
    ///     Gets pending messages ordered by occurrence time.
    /// </summary>
    /// <param name="batchSize">The maximum batch size.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Pending messages.</returns>
    public Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(
        int batchSize,
        DateTime utcNow,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        IReadOnlyList<OutboxMessage> pending = _messages.Values
            .Where(message => message.ProcessedAt is null &&
                              message.DeadLetteredAt is null &&
                              (message.NextAttemptAt is null || message.NextAttemptAt <= utcNow))
            .OrderBy(message => message.OccurredAt)
            .Take(batchSize)
            .ToArray();
        return Task.FromResult(pending);
    }

    /// <summary>
    ///     Atomically claims pending messages for processing and leases them to the caller.
    /// </summary>
    /// <param name="batchSize">The maximum batch size.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="lockOwner">The unique processor identifier that receives the leases.</param>
    /// <param name="lockDuration">How long each claimed message remains leased.</param>
    /// <param name="maxAttempts">The maximum delivery attempts allowed before dead-lettering.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The claimed messages.</returns>
    public Task<IReadOnlyList<OutboxMessage>> ClaimPendingAsync(
        int batchSize,
        DateTime utcNow,
        string lockOwner,
        TimeSpan lockDuration,
        int maxAttempts,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);
        if (string.IsNullOrWhiteSpace(lockOwner))
            throw new ArgumentException("Outbox lock owner cannot be empty.", nameof(lockOwner));
        if (lockDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(lockDuration), "Lock duration must be positive.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxAttempts);

        lock (_sync)
        {
            DateTime lockedUntil = utcNow.Add(lockDuration);
            OutboxMessage[] claimed = _messages.Values
                .Where(message => message.ProcessedAt is null &&
                                  message.DeadLetteredAt is null &&
                                  message.Attempts < maxAttempts &&
                                  (message.NextAttemptAt is null || message.NextAttemptAt <= utcNow) &&
                                  (message.LockedUntil is null || message.LockedUntil <= utcNow))
                .OrderBy(message => message.OccurredAt)
                .Take(batchSize)
                .ToArray();
            OutboxMessage[] leased = claimed
                .Select(message => Clone(message, lockOwner, lockedUntil))
                .ToArray();
            foreach (OutboxMessage message in claimed)
            {
                message.LockedUntil = lockedUntil;
                message.LockOwner = lockOwner;
            }

            return Task.FromResult<IReadOnlyList<OutboxMessage>>(leased);
        }
    }

    /// <summary>
    ///     Marks a message as processed.
    /// </summary>
    /// <param name="id">The message identifier.</param>
    /// <param name="processedAt">The UTC processing timestamp.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public Task MarkProcessedAsync(Guid id, DateTime processedAt, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_messages.TryGetValue(id, out OutboxMessage? message))
        {
            message.ProcessedAt = processedAt;
            message.LastError = null;
            message.LockedUntil = null;
            message.LockOwner = null;
        }

        return Task.CompletedTask;
    }

    /// <summary>
    ///     Marks a message as failed and schedules a retry.
    /// </summary>
    /// <param name="id">The message identifier.</param>
    /// <param name="error">The error message.</param>
    /// <param name="nextAttemptAt">The next UTC retry timestamp.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public Task MarkFailedAsync(
        Guid id,
        string error,
        DateTime nextAttemptAt,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_messages.TryGetValue(id, out OutboxMessage? message))
        {
            message.Attempts++;
            message.LastError = error;
            message.NextAttemptAt = nextAttemptAt;
            message.LockedUntil = null;
            message.LockOwner = null;
        }

        return Task.CompletedTask;
    }

    /// <summary>
    ///     Marks a message as dead-lettered after exhausting its delivery attempts.
    /// </summary>
    /// <param name="id">The message identifier.</param>
    /// <param name="error">The error message.</param>
    /// <param name="deadLetteredAt">The UTC dead-letter timestamp.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public Task MarkDeadLetteredAsync(
        Guid id,
        string error,
        DateTime deadLetteredAt,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_messages.TryGetValue(id, out OutboxMessage? message))
        {
            message.Attempts++;
            message.LastError = error;
            message.NextAttemptAt = null;
            message.DeadLetteredAt = deadLetteredAt;
            message.LockedUntil = null;
            message.LockOwner = null;
        }

        return Task.CompletedTask;
    }

    private static OutboxMessage Clone(OutboxMessage message, string lockOwner, DateTime lockedUntil) => new()
    {
        Id = message.Id,
        Type = message.Type,
        Payload = message.Payload,
        TenantId = message.TenantId,
        UserId = message.UserId,
        CorrelationId = message.CorrelationId,
        IdempotencyKey = message.IdempotencyKey,
        OccurredAt = message.OccurredAt,
        ProcessedAt = message.ProcessedAt,
        Attempts = message.Attempts,
        LastError = message.LastError,
        NextAttemptAt = message.NextAttemptAt,
        LockedUntil = lockedUntil,
        LockOwner = lockOwner,
        DeadLetteredAt = message.DeadLetteredAt
    };
}