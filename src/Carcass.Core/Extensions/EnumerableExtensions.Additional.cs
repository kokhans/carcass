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

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides additional extension methods for enumerable sequences.
/// </summary>
public static partial class EnumerableExtensions
{
    /// <summary>
    ///     Determines whether the sequence is null or contains no elements.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <returns><c>true</c> when the sequence is null or empty; otherwise, <c>false</c>.</returns>
    public static bool IsNullOrEmpty<T>(this IEnumerable<T>? source)
    {
        if (source is null)
            return true;

        if (source is ICollection<T> collection)
            return collection.Count == 0;

        if (source is IReadOnlyCollection<T> readOnlyCollection)
            return readOnlyCollection.Count == 0;

        using IEnumerator<T> enumerator = source.GetEnumerator();
        return !enumerator.MoveNext();
    }

    /// <summary>
    ///     Filters out null elements from the sequence.
    /// </summary>
    /// <typeparam name="T">The type of non-null elements in the sequence.</typeparam>
    /// <param name="source">The sequence to filter.</param>
    /// <returns>A sequence containing only non-null elements.</returns>
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?>? source) where T : class
    {
        if (source is null)
            yield break;

        foreach (T? item in source)
        {
            if (item is not null)
                yield return item;
        }
    }

    /// <summary>
    ///     Determines whether the sequence contains any of the specified values.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="values">The values to find.</param>
    /// <returns><c>true</c> if the sequence contains any value; otherwise, <c>false</c>.</returns>
    public static bool ContainsAny<T>(this IEnumerable<T>? source, params T[] values)
    {
        if (source is null || values is null || values.Length == 0)
            return false;

        HashSet<T> valueSet = [.. values];
        return source.Any(valueSet.Contains);
    }

    /// <summary>
    ///     Determines whether the sequence contains all of the specified values.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="values">The values to find.</param>
    /// <returns>
    ///     <c>true</c> when every specified value is present; otherwise, <c>false</c>. An empty value set returns
    ///     <c>true</c> for a non-null sequence.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool ContainsAll<T>(this IEnumerable<T>? source, params T[] values)
    {
        if (source is null)
            return false;

        ArgumentNullException.ThrowIfNull(values);

        if (values.Length == 0)
            return true;

        HashSet<T> remaining = [.. values];
        foreach (T item in source)
        {
            remaining.Remove(item);
            if (remaining.Count == 0)
                return true;
        }

        return remaining.Count == 0;
    }

    /// <summary>
    ///     Splits the sequence into matching and non-matching elements.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to partition.</param>
    /// <param name="predicate">The predicate used to classify elements.</param>
    /// <returns>
    ///     A tuple containing the elements that match the predicate and the elements that do not match the predicate.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static (IReadOnlyList<T> Matching, IReadOnlyList<T> NonMatching) Partition<T>(
        this IEnumerable<T> source,
        Func<T, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        List<T> matching = [];
        List<T> nonMatching = [];
        foreach (T item in source)
        {
            if (predicate(item))
                matching.Add(item);
            else
                nonMatching.Add(item);
        }

        return (matching.AsReadOnly(), nonMatching.AsReadOnly());
    }

    /// <summary>
    ///     Returns the zero-based index of the first occurrence of a value in the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="value">The value to locate.</param>
    /// <param name="equalityComparer">An optional comparer used to compare values.</param>
    /// <returns>The zero-based index of the value, or -1 when the value is not found.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static int IndexOf<T>(
        this IEnumerable<T> source,
        T value,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        IEqualityComparer<T> comparer = equalityComparer ?? EqualityComparer<T>.Default;
        int index = 0;
        foreach (T item in source)
        {
            if (comparer.Equals(item, value))
                return index;

            index++;
        }

        return -1;
    }

    /// <summary>
    ///     Asynchronously executes an action for each element in the sequence in order.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The action to execute for each element.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="action" /> is null.
    /// </exception>
    public static async Task ForEachAsync<T>(
        this IEnumerable<T> source,
        Func<T, CancellationToken, Task> action,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(action);

        foreach (T item in source)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await action(item, cancellationToken).ConfigureAwait(false);
        }
    }
}