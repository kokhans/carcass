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

using System.Runtime.CompilerServices;

namespace Carcass.Data.Core.Domain.Entities;

/// <summary>
///     Provides optional identity-based equality for domain entities.
/// </summary>
/// <typeparam name="TId">The entity identifier type.</typeparam>
public abstract class Entity<TId> : IEquatable<Entity<TId>> where TId : notnull
{
    /// <summary>
    ///     Creates an entity without an assigned identifier for persistence materialization.
    /// </summary>
    protected Entity()
    {
    }

    /// <summary>
    ///     Creates an entity with the specified identifier.
    /// </summary>
    /// <param name="id">The entity identifier.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="id" /> is null.</exception>
    protected Entity(TId id)
    {
        ArgumentNullException.ThrowIfNull(id);

        Id = id;
    }

    /// <summary>
    ///     Gets the entity identifier.
    /// </summary>
    public TId Id { get; protected set; } = default!;

    private bool IsTransient => EqualityComparer<TId>.Default.Equals(Id, default!);

    /// <summary>
    ///     Determines whether the entity has the same type and identifier as another entity.
    /// </summary>
    /// <param name="other">The other entity.</param>
    /// <returns><c>true</c> when both entities have the same type and non-default identifier; otherwise, <c>false</c>.</returns>
    public bool Equals(Entity<TId>? other)
    {
        if (other is null)
            return false;

        if (ReferenceEquals(this, other))
            return true;

        if (GetType() != other.GetType())
            return false;

        if (IsTransient || other.IsTransient)
            return false;

        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    /// <summary>
    ///     Determines whether the entity equals another object.
    /// </summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns><c>true</c> when <paramref name="obj" /> is an entity with the same type and identifier; otherwise, <c>false</c>.</returns>
    public override bool Equals(object? obj) =>
        Equals(obj as Entity<TId>);

    /// <summary>
    ///     Returns a hash code based on the entity type and identifier.
    /// </summary>
    /// <returns>The entity hash code.</returns>
    public override int GetHashCode() =>
        IsTransient
            ? RuntimeHelpers.GetHashCode(this)
            : HashCode.Combine(GetType(), Id);

    /// <summary>
    ///     Compares two entities for equality.
    /// </summary>
    /// <param name="left">The left entity.</param>
    /// <param name="right">The right entity.</param>
    /// <returns><c>true</c> when the entities are equal; otherwise, <c>false</c>.</returns>
    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) =>
        Equals(left, right);

    /// <summary>
    ///     Compares two entities for inequality.
    /// </summary>
    /// <param name="left">The left entity.</param>
    /// <param name="right">The right entity.</param>
    /// <returns><c>true</c> when the entities are not equal; otherwise, <c>false</c>.</returns>
    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) =>
        !Equals(left, right);
}