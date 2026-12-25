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

using Carcass.Data.Core.EventSourcing.Events;

namespace Carcass.Data.Core.EventSourcing.EventStores.Abstracts;

/// <summary>
///     Stores and reads event streams with optimistic concurrency.
/// </summary>
public interface IEventStore
{
    /// <summary>
    ///     Appends events to an aggregate stream when the expected version matches.
    /// </summary>
    /// <param name="aggregateType">The aggregate type name.</param>
    /// <param name="aggregateId">The aggregate identifier.</param>
    /// <param name="expectedVersion">The expected current version, or -1 for a new stream.</param>
    /// <param name="events">The events to append.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The last appended version.</returns>
    Task<long> AppendEventsAsync(
        string aggregateType,
        Guid aggregateId,
        long expectedVersion,
        IReadOnlyCollection<StoredEvent> events,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Loads events for an aggregate stream starting at a version.
    /// </summary>
    /// <param name="aggregateType">The aggregate type name.</param>
    /// <param name="aggregateId">The aggregate identifier.</param>
    /// <param name="fromVersion">The inclusive starting version.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The ordered stored events.</returns>
    Task<IReadOnlyList<StoredEvent>> LoadEventsAsync(
        string aggregateType,
        Guid aggregateId,
        long fromVersion = 0,
        CancellationToken cancellationToken = default
    );
}