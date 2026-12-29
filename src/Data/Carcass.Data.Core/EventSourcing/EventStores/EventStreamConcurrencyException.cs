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

namespace Carcass.Data.Core.EventSourcing.EventStores;

/// <summary>
///     Represents an optimistic concurrency failure while appending events.
/// </summary>
public sealed class EventStreamConcurrencyException : InvalidOperationException
{
    /// <summary>
    ///     Creates an event stream concurrency exception with complete conflict details.
    /// </summary>
    /// <param name="aggregateType">The aggregate type name.</param>
    /// <param name="aggregateId">The aggregate identifier.</param>
    /// <param name="expectedVersion">The expected stream version.</param>
    /// <param name="actualVersion">The actual stream version when known.</param>
    /// <param name="innerException">The optional provider exception.</param>
    public EventStreamConcurrencyException(
        string aggregateType,
        Guid aggregateId,
        long expectedVersion,
        long? actualVersion,
        Exception? innerException = null
    ) : base(
        actualVersion.HasValue
            ? $"Concurrency conflict for aggregate '{aggregateType}' ({aggregateId}). Expected version {expectedVersion}, actual {actualVersion.Value}."
            : $"Concurrency conflict for aggregate '{aggregateType}' ({aggregateId}). Expected version {expectedVersion}, actual version is unknown.",
        innerException
    )
    {
        AggregateType = aggregateType;
        AggregateId = aggregateId;
        ExpectedVersion = expectedVersion;
        ActualVersion = actualVersion;
    }

    /// <summary>
    ///     Gets the aggregate type name.
    /// </summary>
    public string AggregateType { get; }

    /// <summary>
    ///     Gets the aggregate identifier.
    /// </summary>
    public Guid AggregateId { get; }

    /// <summary>
    ///     Gets the expected stream version.
    /// </summary>
    public long ExpectedVersion { get; }

    /// <summary>
    ///     Gets the actual stream version when it was observed.
    /// </summary>
    public long? ActualVersion { get; }
}