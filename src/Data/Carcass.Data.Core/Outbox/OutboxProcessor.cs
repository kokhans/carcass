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
using Carcass.Data.Core.Outbox.Abstracts;

namespace Carcass.Data.Core.Outbox;

/// <summary>
///     Processes pending outbox messages with retry scheduling.
/// </summary>
public sealed class OutboxProcessor(
    IOutboxStore outboxStore,
    TimeProvider? timeProvider = null
)
{
    private readonly IOutboxStore _outboxStore = outboxStore ?? throw new ArgumentNullException(nameof(outboxStore));
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    /// <summary>
    ///     Processes a pending batch.
    /// </summary>
    /// <param name="batchSize">The maximum batch size.</param>
    /// <param name="handler">The message handler.</param>
    /// <param name="retryDelay">The delay before a failed message is retried.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The number of successfully processed messages.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="handler" /> is null.</exception>
    public async Task<int> ProcessBatchAsync(
        int batchSize,
        Func<OutboxMessage, CancellationToken, Task> handler,
        TimeSpan? retryDelay = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentVerifier.NotNull(handler, nameof(handler));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        IReadOnlyList<OutboxMessage> messages = await _outboxStore.GetPendingAsync(
            batchSize,
            utcNow,
            cancellationToken
        );
        int processed = 0;
        foreach (OutboxMessage message in messages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await handler(message, cancellationToken);
                await _outboxStore.MarkProcessedAsync(
                    message.Id,
                    _timeProvider.GetUtcNow().UtcDateTime,
                    cancellationToken
                );
                processed++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await _outboxStore.MarkFailedAsync(
                    message.Id,
                    exception.Message,
                    _timeProvider.GetUtcNow().UtcDateTime + (retryDelay ?? TimeSpan.FromSeconds(30)),
                    cancellationToken
                );
            }
        }

        return processed;
    }
}