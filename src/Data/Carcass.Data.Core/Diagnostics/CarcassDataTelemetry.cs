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
using System.Diagnostics.Metrics;

namespace Carcass.Data.Core.Diagnostics;

/// <summary>
///     Defines standardized ActivitySource, Meter, instrument, and tag names for Carcass data operations.
/// </summary>
public static class CarcassDataTelemetry
{
    /// <summary>
    ///     Gets the shared data ActivitySource name.
    /// </summary>
    public const string ActivitySourceName = "Carcass.Data";

    /// <summary>
    ///     Gets the shared data Meter name.
    /// </summary>
    public const string MeterName = "Carcass.Data";

    /// <summary>
    ///     Gets the aggregate type tag name.
    /// </summary>
    public const string AggregateTypeTag = "carcass.aggregate_type";

    /// <summary>
    ///     Gets the event type tag name.
    /// </summary>
    public const string EventTypeTag = "carcass.event_type";

    /// <summary>
    ///     Gets the outbox message type tag name.
    /// </summary>
    public const string OutboxTypeTag = "carcass.outbox_type";

    /// <summary>
    ///     Gets the outcome tag name.
    /// </summary>
    public const string OutcomeTag = "carcass.outcome";

    /// <summary>
    ///     Gets the tenant identifier tag name.
    /// </summary>
    public const string TenantIdTag = "carcass.tenant_id";

    /// <summary>
    ///     Gets the correlation identifier tag name.
    /// </summary>
    public const string CorrelationIdTag = "carcass.correlation_id";

    /// <summary>
    ///     Gets the shared data activity source.
    /// </summary>
    public static ActivitySource ActivitySource { get; } = new(ActivitySourceName);

    /// <summary>
    ///     Gets the shared data meter.
    /// </summary>
    public static Meter Meter { get; } = new(MeterName);

    /// <summary>
    ///     Gets the event append duration histogram in milliseconds.
    /// </summary>
    public static Histogram<double> EventAppendDuration { get; } = Meter.CreateHistogram<double>(
        "carcass.data.event.append.duration",
        "ms",
        "Duration of event append operations."
    );

    /// <summary>
    ///     Gets the appended event counter.
    /// </summary>
    public static Counter<long> EventsAppended { get; } = Meter.CreateCounter<long>(
        "carcass.data.events.appended",
        "events",
        "Number of domain events appended to event stores."
    );

    /// <summary>
    ///     Gets the event append failure counter.
    /// </summary>
    public static Counter<long> EventAppendFailures { get; } = Meter.CreateCounter<long>(
        "carcass.data.events.append.failures",
        "failures",
        "Number of failed event append operations."
    );

    /// <summary>
    ///     Gets the outbox handler duration histogram in milliseconds.
    /// </summary>
    public static Histogram<double> OutboxHandlerDuration { get; } = Meter.CreateHistogram<double>(
        "carcass.data.outbox.handler.duration",
        "ms",
        "Duration of outbox message handlers."
    );

    /// <summary>
    ///     Gets the processed outbox message counter.
    /// </summary>
    public static Counter<long> OutboxProcessed { get; } = Meter.CreateCounter<long>(
        "carcass.data.outbox.processed",
        "messages",
        "Number of outbox messages processed successfully."
    );

    /// <summary>
    ///     Gets the failed outbox message counter.
    /// </summary>
    public static Counter<long> OutboxFailed { get; } = Meter.CreateCounter<long>(
        "carcass.data.outbox.failed",
        "messages",
        "Number of outbox message handler failures."
    );

    /// <summary>
    ///     Gets the scheduled outbox retry counter.
    /// </summary>
    public static Counter<long> OutboxRetryScheduled { get; } = Meter.CreateCounter<long>(
        "carcass.data.outbox.retries",
        "retries",
        "Number of outbox retries scheduled after failures."
    );

    /// <summary>
    ///     Gets the dead-lettered outbox message counter.
    /// </summary>
    public static Counter<long> OutboxDeadLettered { get; } = Meter.CreateCounter<long>(
        "carcass.data.outbox.dead_lettered",
        "messages",
        "Number of outbox messages dead-lettered after exhausting attempts."
    );

    /// <summary>
    ///     Gets the outbox pending batch size histogram.
    /// </summary>
    public static Histogram<int> OutboxBacklog { get; } = Meter.CreateHistogram<int>(
        "carcass.data.outbox.backlog",
        "messages",
        "Number of pending outbox messages observed in a processing batch."
    );

    /// <summary>
    ///     Gets the processed inbox message counter.
    /// </summary>
    public static Counter<long> InboxProcessed { get; } = Meter.CreateCounter<long>(
        "carcass.data.inbox.processed",
        "messages",
        "Number of inbox messages marked as processed."
    );

    /// <summary>
    ///     Gets the duplicate inbox message counter.
    /// </summary>
    public static Counter<long> InboxDuplicates { get; } = Meter.CreateCounter<long>(
        "carcass.data.inbox.duplicates",
        "messages",
        "Number of duplicate inbox message deliveries observed."
    );
}