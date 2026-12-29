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
using Carcass.Data.Core.Domain.Entities;

namespace Carcass.Data.Core.Domain.Aggregates;

/// <summary>
///     Provides optional aggregate root behavior for state-based domain models.
/// </summary>
/// <typeparam name="TId">The aggregate root identifier type.</typeparam>
public abstract class AggregateRoot<TId> : Entity<TId> where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>
    ///     Creates an aggregate root without an assigned identifier for persistence materialization.
    /// </summary>
    protected AggregateRoot()
    {
    }

    /// <summary>
    ///     Creates an aggregate root with the specified identifier.
    /// </summary>
    /// <param name="id">The aggregate root identifier.</param>
    protected AggregateRoot(TId id) : base(id)
    {
    }

    /// <summary>
    ///     Gets the uncommitted domain events raised by the aggregate root.
    /// </summary>
    public ReadOnlyCollection<IDomainEvent> DomainEvents =>
        _domainEvents.AsReadOnly();

    /// <summary>
    ///     Records a domain event for dispatch after the aggregate root is persisted.
    /// </summary>
    /// <param name="domainEvent">The domain event.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="domainEvent" /> is null.</exception>
    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _domainEvents.Add(domainEvent);
    }

    /// <summary>
    ///     Removes all uncommitted domain events after they are dispatched or persisted.
    /// </summary>
    public void ClearDomainEvents() =>
        _domainEvents.Clear();
}