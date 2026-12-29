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

using System.Collections.ObjectModel;
using Carcass.Data.Core.Domain.DomainEvents;

// ReSharper disable MemberCanBePrivate.Global

namespace Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;

/// <summary>
///     Represents the base class for implementing event-sourced aggregates.
///     Provides functionality for managing aggregate identity, event application, versioning, and event history.
/// </summary>
public abstract class Aggregate
{
    private readonly List<IDomainEvent> _domainEvents = [];

    // ReSharper disable once PropertyCanBeMadeInitOnly.Global
    /// <summary>
    ///     Gets or sets the unique identifier of the aggregate.
    /// </summary>
    /// <value>
    ///     A globally unique identifier (GUID) that identifies the aggregate instance.
    /// </value>
    public Guid Id { get; set; }

    /// <summary>
    ///     Represents the version of the aggregate, indicating the state of the aggregate in terms of event sequence.
    /// </summary>
    /// <remarks>
    ///     This property is used to track the current version of the aggregate, which reflects the number of changes (events)
    ///     that have been applied to it. This value is critical for maintaining concurrency and ensuring consistency when
    ///     persisting changes.
    /// </remarks>
    /// <value>
    ///     A <see cref="long" /> value representing the version of the aggregate.
    ///     The initial value is set to -1, indicating that the aggregate has not been initialized with any events.
    /// </value>
    /// <exception cref="InvalidOperationException">
    ///     Thrown during certain operations if the version information is not set correctly or is inconsistent with the event
    ///     stream.
    /// </exception>
    public long Version { get; set; } = -1;

    /// <summary>
    ///     Gets the uncommitted domain events applied to the aggregate.
    /// </summary>
    public ReadOnlyCollection<IDomainEvent> DomainEvents =>
        _domainEvents.AsReadOnly();

    /// <summary>
    ///     Applies a domain event to the aggregate state.
    /// </summary>
    /// <param name="event">The domain event to apply.</param>
    protected abstract void When(IDomainEvent @event);

    // ReSharper disable once UnusedMember.Global
    /// <summary>
    ///     Applies a domain event, updates aggregate state, increments the version, and records the event.
    /// </summary>
    /// <param name="event">The domain event to apply.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="event" /> is null.</exception>
    public void Apply(IDomainEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        When(@event);
        Version++;
        _domainEvents.Add(@event);
    }

    /// <summary>
    ///     Clears uncommitted domain events after they are persisted.
    /// </summary>
    public void ClearDomainEvents() => _domainEvents.Clear();

    /// <summary>
    ///     Loads persisted domain events into the aggregate without recording them as uncommitted events.
    /// </summary>
    /// <param name="version">The stream version after replay.</param>
    /// <param name="history">The persisted domain events to replay.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="history" /> is null.</exception>
    public void Load(long version, IEnumerable<IDomainEvent> history)
    {
        ArgumentNullException.ThrowIfNull(history);

        Version = version;

        foreach (IDomainEvent @event in history)
            When(@event);
    }
}