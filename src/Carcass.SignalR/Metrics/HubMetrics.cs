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

using System.Diagnostics.Metrics;
using Carcass.Core;

namespace Carcass.SignalR.Metrics;

/// <summary>
///     In-memory metrics implementation backed by a .NET Meter.
/// </summary>
public sealed class HubMetrics : IHubMetrics, IDisposable
{
    private readonly Meter _meter = new("Carcass.SignalR");
    private readonly Counter<long> _publishedCounter;
    private readonly Counter<long> _publishFailedCounter;
    private readonly Counter<long> _outboxQueuedCounter;
    private readonly Counter<long> _invocationCounter;
    private readonly Counter<long> _errorCounter;
    private readonly Counter<long> _retryCounter;
    private long _published;
    private long _publishFailed;
    private long _outboxQueued;
    private long _invocations;
    private long _errors;
    private long _retries;

    /// <summary>
    ///     Creates SignalR metrics.
    /// </summary>
    public HubMetrics()
    {
        _publishedCounter = _meter.CreateCounter<long>("carcass.signalr.published");
        _publishFailedCounter = _meter.CreateCounter<long>("carcass.signalr.publish_failed");
        _outboxQueuedCounter = _meter.CreateCounter<long>("carcass.signalr.outbox_queued");
        _invocationCounter = _meter.CreateCounter<long>("carcass.signalr.invocations");
        _errorCounter = _meter.CreateCounter<long>("carcass.signalr.errors");
        _retryCounter = _meter.CreateCounter<long>("carcass.signalr.retries");
    }

    /// <summary>
    ///     Records a successful publication.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    /// <param name="count">The number of messages published.</param>
    public void RecordPublished(string hubName, int count = 1)
    {
        ArgumentVerifier.NotNull(hubName, nameof(hubName));
        Interlocked.Add(ref _published, count);
        _publishedCounter.Add(count, new KeyValuePair<string, object?>("hub", hubName));
    }

    /// <summary>
    ///     Records a failed publication.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    public void RecordPublishFailed(string hubName)
    {
        ArgumentVerifier.NotNull(hubName, nameof(hubName));
        Interlocked.Increment(ref _publishFailed);
        _publishFailedCounter.Add(1, new KeyValuePair<string, object?>("hub", hubName));
    }

    /// <summary>
    ///     Records a message queued to the outbox.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    public void RecordOutboxQueued(string hubName)
    {
        ArgumentVerifier.NotNull(hubName, nameof(hubName));
        Interlocked.Increment(ref _outboxQueued);
        _outboxQueuedCounter.Add(1, new KeyValuePair<string, object?>("hub", hubName));
    }

    /// <summary>
    ///     Records a hub invocation.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    /// <param name="methodName">The method name.</param>
    public void RecordInvocation(string hubName, string methodName)
    {
        ArgumentVerifier.NotNull(hubName, nameof(hubName));
        ArgumentVerifier.NotNull(methodName, nameof(methodName));
        Interlocked.Increment(ref _invocations);
        _invocationCounter.Add(
            1,
            new KeyValuePair<string, object?>("hub", hubName),
            new KeyValuePair<string, object?>("method", methodName)
        );
    }

    /// <summary>
    ///     Records a mapped hub error.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    /// <param name="errorType">The error type.</param>
    public void RecordError(string hubName, string errorType)
    {
        ArgumentVerifier.NotNull(hubName, nameof(hubName));
        ArgumentVerifier.NotNull(errorType, nameof(errorType));
        Interlocked.Increment(ref _errors);
        _errorCounter.Add(
            1,
            new KeyValuePair<string, object?>("hub", hubName),
            new KeyValuePair<string, object?>("error", errorType)
        );
    }

    /// <summary>
    ///     Records an outbox dispatch retry.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    public void RecordRetry(string hubName)
    {
        ArgumentVerifier.NotNull(hubName, nameof(hubName));
        Interlocked.Increment(ref _retries);
        _retryCounter.Add(1, new KeyValuePair<string, object?>("hub", hubName));
    }

    /// <summary>
    ///     Gets a snapshot of recorded counters.
    /// </summary>
    /// <returns>The metrics snapshot.</returns>
    public HubMetricsSnapshot GetSnapshot() => new(
        Interlocked.Read(ref _published),
        Interlocked.Read(ref _publishFailed),
        Interlocked.Read(ref _outboxQueued),
        Interlocked.Read(ref _invocations),
        Interlocked.Read(ref _errors),
        Interlocked.Read(ref _retries)
    );

    /// <summary>
    ///     Disposes the meter.
    /// </summary>
    public void Dispose() => _meter.Dispose();
}

/// <summary>
///     Represents a snapshot of SignalR metrics counters.
/// </summary>
public sealed record HubMetricsSnapshot(
    long Published,
    long PublishFailed,
    long OutboxQueued,
    long Invocations,
    long Errors,
    long Retries
);