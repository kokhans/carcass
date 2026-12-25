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

using System.Diagnostics;
using Carcass.Core;
using Carcass.Data.Core.Diagnostics;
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
        ArgumentVerifier.NotNull(handler);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        using Activity? batchActivity = CarcassDataTelemetry.ActivitySource.StartActivity("outbox.process-batch");
        IReadOnlyList<OutboxMessage> messages = await _outboxStore.GetPendingAsync(
            batchSize,
            utcNow,
            cancellationToken
        );
        CarcassDataTelemetry.OutboxBacklog.Record(messages.Count);
        batchActivity?.SetTag(CarcassDataTelemetry.OutcomeTag, "observed");
        int processed = 0;
        foreach (OutboxMessage message in messages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using Activity? messageActivity = CarcassDataTelemetry.ActivitySource.StartActivity("outbox.handle");
            messageActivity?.SetTag(CarcassDataTelemetry.OutboxTypeTag, message.Type);
            if (!string.IsNullOrWhiteSpace(message.TenantId))
                messageActivity?.SetTag(CarcassDataTelemetry.TenantIdTag, message.TenantId);
            if (!string.IsNullOrWhiteSpace(message.CorrelationId))
                messageActivity?.SetTag(CarcassDataTelemetry.CorrelationIdTag, message.CorrelationId);
            KeyValuePair<string, object?>[] tags =
            [
                new(CarcassDataTelemetry.OutboxTypeTag, message.Type)
            ];
            long started = Stopwatch.GetTimestamp();
            try
            {
                await handler(message, cancellationToken);
                await _outboxStore.MarkProcessedAsync(
                    message.Id,
                    _timeProvider.GetUtcNow().UtcDateTime,
                    cancellationToken
                );
                CarcassDataTelemetry.OutboxProcessed.Add(1, tags);
                messageActivity?.SetStatus(ActivityStatusCode.Ok);
                processed++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                CarcassDataTelemetry.OutboxFailed.Add(1, tags);
                CarcassDataTelemetry.OutboxRetryScheduled.Add(1, tags);
                messageActivity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                await _outboxStore.MarkFailedAsync(
                    message.Id,
                    exception.Message,
                    _timeProvider.GetUtcNow().UtcDateTime + (retryDelay ?? TimeSpan.FromSeconds(30)),
                    cancellationToken
                );
            }
            finally
            {
                CarcassDataTelemetry.OutboxHandlerDuration.Record(
                    Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                    tags
                );
            }
        }

        return processed;
    }
}