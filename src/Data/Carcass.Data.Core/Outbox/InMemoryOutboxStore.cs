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

    /// <summary>
    ///     Adds an outbox message.
    /// </summary>
    /// <param name="message">The message to add.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(message, nameof(message));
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
                              (message.NextAttemptAt is null || message.NextAttemptAt <= utcNow))
            .OrderBy(message => message.OccurredAt)
            .Take(batchSize)
            .ToArray();
        return Task.FromResult(pending);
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
        }

        return Task.CompletedTask;
    }
}