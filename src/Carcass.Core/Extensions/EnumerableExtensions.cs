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
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for enumerable sequences, lists, and dictionaries.
/// </summary>
public static class EnumerableExtensions
{
    /// <summary>
    ///     Retrieves the value associated with the specified key. If the key is not found, adds the specified value to the
    ///     dictionary and returns it.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary in which to search for the key or add the value.</param>
    /// <param name="key">The key to locate or add in the dictionary.</param>
    /// <param name="value">The value to add if the key is not found in the dictionary.</param>
    /// <returns>The value associated with the key if it exists in the dictionary; otherwise, the newly added value.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the dictionary or key is null.</exception>
    public static TValue? GetOrAdd<TKey, TValue>(
        this Dictionary<TKey, TValue> dictionary,
        TKey key,
        TValue? value
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(key);

        ref TValue? valueRef = ref CollectionsMarshal.GetValueRefOrAddDefault(dictionary, key, out bool exists);
        if (exists)
            return valueRef;

        valueRef = value;

        return value;
    }

    /// <summary>
    ///     Attempts to update the value associated with the specified key in the dictionary.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to perform the update operation on.</param>
    /// <param name="key">The key whose value should be updated.</param>
    /// <param name="value">The new value to associate with the specified key.</param>
    /// <returns><c>true</c> if the value was successfully updated; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the dictionary or key is null.</exception>
    public static bool TryUpdate<TKey, TValue>(
        this Dictionary<TKey, TValue> dictionary,
        TKey key,
        TValue value
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(key);

        ref TValue valueRef = ref CollectionsMarshal.GetValueRefOrNullRef(dictionary, key);
        if (Unsafe.IsNullRef(ref valueRef))
            return false;

        valueRef = value;

        return true;
    }

    /// <summary>
    ///     Selects a random element from the given list.
    /// </summary>
    /// <typeparam name="T">The type of elements in the list.</typeparam>
    /// <param name="source">The list from which to select a random element.</param>
    /// <returns>The randomly selected element, or the default value of the type if the list is empty.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the source list is null.</exception>
    public static T? Random<T>(this IList<T>? source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (source.Count == 0)
            return default;

        return source[System.Random.Shared.Next(0, source.Count)];
    }

    /// <summary>
    ///     Multiplies all integers in the given list and returns the product.
    /// </summary>
    /// <param name="source">The list of integers to multiply. Can be null or empty.</param>
    /// <returns>The product of all integers in the list, or <c>null</c> if the list is null or empty.</returns>
    public static int? Multiply(this IList<int>? source)
    {
        if (source is null || source.Count == 0)
            return null;

        int product = 1;
        foreach (int value in source)
            product *= value;

        return product;
    }

    /// <summary>
    ///     Determines whether the elements in the provided list follow a sequential order.
    /// </summary>
    /// <param name="source">The list of byte elements to check.</param>
    /// <returns>
    ///     <c>true</c> if all elements are sequential, <c>false</c> if they are not, or <c>null</c> if the list is null
    ///     or empty.
    /// </returns>
    public static bool? IsSequential(this IList<byte>? source) =>
        IsSequentialCore(source, value => value);

    /// <summary>
    ///     Determines whether the elements in the given list of integers are in sequential order.
    /// </summary>
    /// <param name="source">The list of integers to check.</param>
    /// <returns>
    ///     <c>true</c> if all elements are sequential, <c>false</c> if they are not, or <c>null</c> if the list is null
    ///     or empty.
    /// </returns>
    public static bool? IsSequential(this IList<int>? source) =>
        IsSequentialCore(source, value => value);

    /// <summary>
    ///     Determines whether the elements in the provided list are sequentially ordered.
    /// </summary>
    /// <param name="source">The list of long integers to check.</param>
    /// <returns>
    ///     <c>true</c> if all elements are sequential, <c>false</c> if they are not, or <c>null</c> if the list is null
    ///     or empty.
    /// </returns>
    public static bool? IsSequential(this IList<long>? source) =>
        IsSequentialCore(source, value => value);

    private static bool? IsSequentialCore<T>(IList<T>? source, Func<T, long> selector)
    {
        if (source is null || source.Count == 0)
            return null;

        for (int i = 1; i < source.Count; i++)
        {
            if (selector(source[i]) != selector(source[i - 1]) + 1)
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Converts an <see cref="IList{T}" /> to a <see cref="ReadOnlyCollection{T}" />.
    /// </summary>
    /// <typeparam name="T">The type of elements in the list.</typeparam>
    /// <param name="source">The source list to wrap.</param>
    /// <returns>A read-only wrapper around the provided list.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static ReadOnlyCollection<T> AsReadOnlyCollection<T>(this IList<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new ReadOnlyCollection<T>(source);
    }

    /// <summary>
    ///     Converts an <see cref="IDictionary{TKey, TValue}" /> into a <see cref="ReadOnlyDictionary{TKey, TValue}" />.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="source">The dictionary to wrap.</param>
    /// <returns>A read-only wrapper around the specified dictionary.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static ReadOnlyDictionary<TKey, TValue> AsReadOnlyDictionary<TKey, TValue>(
        this IDictionary<TKey, TValue> source
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(source);

        return new ReadOnlyDictionary<TKey, TValue>(source);
    }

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
    ///     Returns an empty sequence when the source is null.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <returns>The original sequence when it is not null; otherwise, an empty sequence.</returns>
    public static IEnumerable<T> AsEmptyIfNull<T>(this IEnumerable<T>? source) =>
        source ?? Enumerable.Empty<T>();

    /// <summary>
    ///     Determines whether the sequence contains any elements.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <returns><c>true</c> when the sequence contains at least one element; otherwise, <c>false</c>.</returns>
    public static bool HasItems<T>(this IEnumerable<T>? source) =>
        !source.IsNullOrEmpty();

    /// <summary>
    ///     Determines whether the sequence contains no elements.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <returns><c>true</c> when the sequence contains no elements; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static bool None<T>(this IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        using IEnumerator<T> enumerator = source.GetEnumerator();
        return !enumerator.MoveNext();
    }

    /// <summary>
    ///     Determines whether no element in the sequence satisfies the predicate.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="predicate">The predicate to test.</param>
    /// <returns><c>true</c> when no element satisfies the predicate; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static bool None<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        foreach (T item in source)
        {
            if (predicate(item))
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Determines whether the sequence contains exactly one element.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <returns><c>true</c> when the sequence contains exactly one element; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static bool IsSingle<T>(this IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        using IEnumerator<T> enumerator = source.GetEnumerator();
        return enumerator.MoveNext() && !enumerator.MoveNext();
    }

    /// <summary>
    ///     Determines whether the sequence contains exactly the specified number of elements.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="count">The expected element count.</param>
    /// <returns><c>true</c> when the sequence contains exactly <paramref name="count" /> elements; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static bool CountOf<T>(this IEnumerable<T> source, int count)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (count == 0)
            return source.None();

        int actual = 0;
        foreach (T _ in source)
        {
            actual++;
            if (actual > count)
                return false;
        }

        return actual == count;
    }

    /// <summary>
    ///     Counts distinct elements in the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="equalityComparer">An optional equality comparer.</param>
    /// <returns>The number of distinct elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static int CountDistinct<T>(
        this IEnumerable<T> source,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        HashSet<T> set = new(equalityComparer ?? EqualityComparer<T>.Default);
        foreach (T item in source)
            set.Add(item);

        return set.Count;
    }

    /// <summary>
    ///     Determines whether the sequence contains duplicate elements.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="equalityComparer">An optional equality comparer.</param>
    /// <returns><c>true</c> when a duplicate exists; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static bool HasDuplicates<T>(
        this IEnumerable<T> source,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        HashSet<T> set = new(equalityComparer ?? EqualityComparer<T>.Default);
        foreach (T item in source)
        {
            if (!set.Add(item))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Returns the elements that appear more than once in the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="equalityComparer">An optional equality comparer.</param>
    /// <returns>The duplicate elements in the order of their second occurrence.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static IReadOnlyList<T> GetDuplicates<T>(
        this IEnumerable<T> source,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        IEqualityComparer<T> comparer = equalityComparer ?? EqualityComparer<T>.Default;
        HashSet<T> seen = new(comparer);
        HashSet<T> duplicates = new(comparer);
        List<T> result = [];
        foreach (T item in source)
        {
            if (!seen.Add(item) && duplicates.Add(item))
                result.Add(item);
        }

        return result.AsReadOnly();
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
    ///     Filters out null values from the sequence.
    /// </summary>
    /// <typeparam name="T">The type of non-null values in the sequence.</typeparam>
    /// <param name="source">The sequence to filter.</param>
    /// <returns>A sequence containing only non-null values.</returns>
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?>? source) where T : struct
    {
        if (source is null)
            yield break;

        foreach (T? item in source)
        {
            if (item.HasValue)
                yield return item.Value;
        }
    }

    /// <summary>
    ///     Filters the sequence only when the condition is true.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to filter.</param>
    /// <param name="condition">The condition that enables filtering.</param>
    /// <param name="predicate">The predicate to apply when enabled.</param>
    /// <returns>The filtered or original sequence.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static IEnumerable<T> WhereIf<T>(
        this IEnumerable<T> source,
        bool condition,
        Func<T, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        return condition ? source.Where(predicate) : source;
    }

    /// <summary>
    ///     Filters the sequence using both the element and its zero-based index.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to filter.</param>
    /// <param name="predicate">The predicate receiving the index and element.</param>
    /// <returns>The elements that satisfy the predicate.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static IEnumerable<T> WhereIndex<T>(
        this IEnumerable<T> source,
        Func<int, T, bool> predicate
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        return WhereIndexIterator(source, predicate);
    }

    private static IEnumerable<T> WhereIndexIterator<T>(
        IEnumerable<T> source,
        Func<int, T, bool> predicate
    )
    {
        int index = 0;
        foreach (T item in source)
        {
            if (predicate(index, item))
                yield return item;

            index++;
        }
    }

    /// <summary>
    ///     Returns the elements that do not satisfy the predicate.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to filter.</param>
    /// <param name="predicate">The predicate to invert.</param>
    /// <returns>The elements that do not satisfy the predicate.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static IEnumerable<T> WhereNot<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        return source.Where(item => !predicate(item));
    }

    /// <summary>
    ///     Returns every nth element from the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="step">The positive step between returned elements.</param>
    /// <returns>Every <paramref name="step" />th element starting with the first element.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="step" /> is less than 1.</exception>
    public static IEnumerable<T> TakeEvery<T>(this IEnumerable<T> source, int step)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(step, 1);

        return TakeEveryIterator(source, step);
    }

    private static IEnumerable<T> TakeEveryIterator<T>(IEnumerable<T> source, int step)
    {
        int index = 0;
        foreach (T item in source)
        {
            if (index % step == 0)
                yield return item;

            index++;
        }
    }

    /// <summary>
    ///     Returns elements until the predicate becomes true, including the matching element.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="predicate">The predicate that stops the sequence.</param>
    /// <returns>The leading elements through the first matching element.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static IEnumerable<T> TakeUntil<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        return TakeUntilIterator(source, predicate);
    }

    private static IEnumerable<T> TakeUntilIterator<T>(IEnumerable<T> source, Func<T, bool> predicate)
    {
        foreach (T item in source)
        {
            yield return item;
            if (predicate(item))
                yield break;
        }
    }

    /// <summary>
    ///     Skips elements until the predicate becomes true, then returns the matching element and the remaining elements.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="predicate">The predicate that starts the sequence.</param>
    /// <returns>The matching element and all following elements.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static IEnumerable<T> SkipUntil<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        return SkipUntilIterator(source, predicate);
    }

    private static IEnumerable<T> SkipUntilIterator<T>(IEnumerable<T> source, Func<T, bool> predicate)
    {
        bool found = false;
        foreach (T item in source)
        {
            if (!found && predicate(item))
                found = true;

            if (found)
                yield return item;
        }
    }

    /// <summary>
    ///     Returns a slice of the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to slice.</param>
    /// <param name="startIndex">The zero-based start index.</param>
    /// <param name="endIndex">The exclusive end index, or <c>null</c> to read to the end.</param>
    /// <returns>The selected elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="startIndex" /> or <paramref name="endIndex" /> is negative.
    /// </exception>
    public static IReadOnlyList<T> Slice<T>(
        this IEnumerable<T> source,
        int startIndex,
        int? endIndex = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(startIndex);
        if (endIndex is not null)
            ArgumentOutOfRangeException.ThrowIfNegative(endIndex.Value);

        if (endIndex is not null && endIndex.Value <= startIndex)
            return [];

        IEnumerable<T> query = source.Skip(startIndex);
        if (endIndex is not null)
            query = query.Take(endIndex.Value - startIndex);

        return query.ToList().AsReadOnly();
    }

    /// <summary>
    ///     Shuffles the sequence using the Fisher-Yates algorithm.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to shuffle.</param>
    /// <param name="random">An optional random source.</param>
    /// <returns>A shuffled copy of the sequence.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static IReadOnlyList<T> Shuffle<T>(this IEnumerable<T> source, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        List<T> items = [.. source];
        ShuffleInPlace(items, random ?? System.Random.Shared);
        return items.AsReadOnly();
    }

    /// <summary>
    ///     Selects a random subset of elements from the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="count">The maximum number of elements to return.</param>
    /// <param name="random">An optional random source.</param>
    /// <returns>A random subset containing at most <paramref name="count" /> elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static IReadOnlyList<T> RandomElements<T>(
        this IEnumerable<T> source,
        int count,
        Random? random = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (count == 0)
            return [];

        List<T> items = [.. source];
        if (items.Count == 0)
            return [];

        Random randomSource = random ?? System.Random.Shared;
        int resultCount = Math.Min(count, items.Count);
        for (int i = 0; i < resultCount; i++)
        {
            int swapIndex = randomSource.Next(i, items.Count);
            (items[i], items[swapIndex]) = (items[swapIndex], items[i]);
        }

        return items.GetRange(0, resultCount).AsReadOnly();
    }

    private static void ShuffleInPlace<T>(List<T> items, Random random)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int swapIndex = random.Next(i + 1);
            (items[i], items[swapIndex]) = (items[swapIndex], items[i]);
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
    /// <returns>A tuple containing matching and non-matching elements.</returns>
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
    ///     Returns the zero-based index of the last occurrence of a value in the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="value">The value to locate.</param>
    /// <param name="equalityComparer">An optional comparer used to compare values.</param>
    /// <returns>The zero-based index of the last occurrence, or -1 when the value is not found.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static int LastIndexOf<T>(
        this IEnumerable<T> source,
        T value,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        IEqualityComparer<T> comparer = equalityComparer ?? EqualityComparer<T>.Default;
        int index = 0;
        int result = -1;
        foreach (T item in source)
        {
            if (comparer.Equals(item, value))
                result = index;

            index++;
        }

        return result;
    }

    /// <summary>
    ///     Returns all zero-based indexes of the specified value in the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="value">The value to locate.</param>
    /// <param name="equalityComparer">An optional comparer used to compare values.</param>
    /// <returns>The matching zero-based indexes.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static IReadOnlyList<int> IndicesOf<T>(
        this IEnumerable<T> source,
        T value,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        IEqualityComparer<T> comparer = equalityComparer ?? EqualityComparer<T>.Default;
        List<int> indexes = [];
        int index = 0;
        foreach (T item in source)
        {
            if (comparer.Equals(item, value))
                indexes.Add(index);

            index++;
        }

        return indexes.AsReadOnly();
    }

    /// <summary>
    ///     Determines whether the sequence is sorted according to the comparer.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="comparer">An optional comparer.</param>
    /// <returns><c>true</c> when the sequence is sorted; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static bool IsSorted<T>(
        this IEnumerable<T> source,
        IComparer<T>? comparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        IComparer<T> actualComparer = comparer ?? Comparer<T>.Default;
        using IEnumerator<T> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
            return true;

        T previous = enumerator.Current;
        while (enumerator.MoveNext())
        {
            T current = enumerator.Current;
            if (actualComparer.Compare(previous, current) > 0)
                return false;

            previous = current;
        }

        return true;
    }

    /// <summary>
    ///     Transposes a sequence of rows into a sequence of columns.
    /// </summary>
    /// <typeparam name="T">The type of elements in the rows.</typeparam>
    /// <param name="source">The rows to transpose.</param>
    /// <returns>The transposed columns.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or any inner sequence is null.
    /// </exception>
    public static IReadOnlyList<IReadOnlyList<T>> Transpose<T>(this IEnumerable<IEnumerable<T>> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        List<List<T>> rows = [];
        int columnCount = 0;
        foreach (IEnumerable<T> row in source)
        {
            ArgumentNullException.ThrowIfNull(row);
            List<T> values = [.. row];
            rows.Add(values);
            columnCount = Math.Max(columnCount, values.Count);
        }

        if (columnCount == 0)
            return [];

        List<IReadOnlyList<T>> columns = new(columnCount);
        for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
        {
            List<T> column = new(rows.Count);
            foreach (List<T> row in rows)
                column.Add(columnIndex < row.Count ? row[columnIndex] : default!);

            columns.Add(column.AsReadOnly());
        }

        return columns.AsReadOnly();
    }

    /// <summary>
    ///     Inserts a separator between each element in the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to intersperse.</param>
    /// <param name="separator">The separator to insert.</param>
    /// <returns>The elements with separators between them.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static IEnumerable<T> Intersperse<T>(this IEnumerable<T> source, T separator)
    {
        ArgumentNullException.ThrowIfNull(source);

        return IntersperseIterator(source, separator);
    }

    private static IEnumerable<T> IntersperseIterator<T>(IEnumerable<T> source, T separator)
    {
        bool first = true;
        foreach (T item in source)
        {
            if (!first)
                yield return separator;

            yield return item;
            first = false;
        }
    }

    /// <summary>
    ///     Executes an action for each element in the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The action to execute.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="action" /> is null.
    /// </exception>
    public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(action);

        foreach (T item in source)
            action(item);
    }

    /// <summary>
    ///     Executes an action for each element with its zero-based index.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to enumerate.</param>
    /// <param name="action">The action receiving the index and element.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="action" /> is null.
    /// </exception>
    public static void ForEach<T>(this IEnumerable<T> source, Action<int, T> action)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(action);

        int index = 0;
        foreach (T item in source)
        {
            action(index, item);
            index++;
        }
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
    public static Task ForEachAsync<T>(
        this IEnumerable<T> source,
        Func<T, Task> action,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(action);

        return source.ForEachAsync(
            (item, _) => action(item),
            cancellationToken
        );
    }

    /// <summary>
    ///     Attempts to get the first element of the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="value">The first element when present; otherwise, the default value.</param>
    /// <returns><c>true</c> when the sequence contains an element; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static bool TryGetFirst<T>(this IEnumerable<T> source, out T? value)
    {
        ArgumentNullException.ThrowIfNull(source);

        using IEnumerator<T> enumerator = source.GetEnumerator();
        if (enumerator.MoveNext())
        {
            value = enumerator.Current;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    ///     Attempts to get the first element that satisfies the predicate.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="predicate">The predicate to match.</param>
    /// <param name="value">The first matching element when present; otherwise, the default value.</param>
    /// <returns><c>true</c> when a matching element exists; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static bool TryGetFirst<T>(
        this IEnumerable<T> source,
        Func<T, bool> predicate,
        out T? value
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        foreach (T item in source)
        {
            if (predicate(item))
            {
                value = item;
                return true;
            }
        }

        value = default;
        return false;
    }

    /// <summary>
    ///     Attempts to get the only element of the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="value">The single element when present; otherwise, the default value.</param>
    /// <returns><c>true</c> when the sequence contains exactly one element; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static bool TryGetSingle<T>(this IEnumerable<T> source, out T? value)
    {
        ArgumentNullException.ThrowIfNull(source);

        using IEnumerator<T> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            value = default;
            return false;
        }

        T candidate = enumerator.Current;
        if (enumerator.MoveNext())
        {
            value = default;
            return false;
        }

        value = candidate;
        return true;
    }

    /// <summary>
    ///     Aggregates the sequence or returns a fallback value when the sequence is empty.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to aggregate.</param>
    /// <param name="func">The accumulator function.</param>
    /// <param name="defaultValue">The value returned for an empty sequence.</param>
    /// <returns>The aggregated value or <paramref name="defaultValue" />.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="func" /> is null.
    /// </exception>
    public static T AggregateOrDefault<T>(
        this IEnumerable<T> source,
        Func<T, T, T> func,
        T defaultValue = default!
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(func);

        using IEnumerator<T> enumerator = source.GetEnumerator();
        if (!enumerator.MoveNext())
            return defaultValue;

        T accumulator = enumerator.Current;
        while (enumerator.MoveNext())
            accumulator = func(accumulator, enumerator.Current);

        return accumulator;
    }

    /// <summary>
    ///     Converts the sequence to a queue.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The elements to enqueue.</param>
    /// <returns>A queue containing the sequence elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static Queue<T> ToQueue<T>(this IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new Queue<T>(source);
    }

    /// <summary>
    ///     Converts the sequence to a stack.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The elements to push.</param>
    /// <returns>A stack containing the sequence elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static Stack<T> ToStack<T>(this IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new Stack<T>(source);
    }

    /// <summary>
    ///     Converts the sequence to a linked list.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The elements to add.</param>
    /// <returns>A linked list containing the sequence elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static LinkedList<T> ToLinkedList<T>(this IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new LinkedList<T>(source);
    }

    /// <summary>
    ///     Converts the sequence to an observable collection.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The elements to copy.</param>
    /// <returns>An observable collection containing the sequence elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static ObservableCollection<T> ToObservableCollection<T>(this IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new ObservableCollection<T>(source);
    }

    /// <summary>
    ///     Copies the sequence into a read-only collection.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The elements to copy.</param>
    /// <returns>A read-only collection containing the sequence elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static ReadOnlyCollection<T> ToReadOnlyCollection<T>(this IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new List<T>(source).AsReadOnly();
    }

    /// <summary>
    ///     Joins sequence elements into a delimited string.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The elements to join.</param>
    /// <param name="separator">The delimiter placed between elements.</param>
    /// <returns>The joined string.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="separator" /> is null.
    /// </exception>
    public static string ToDelimitedString<T>(
        this IEnumerable<T> source,
        string separator = ","
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(separator);

        return string.Join(separator, source);
    }

    /// <summary>
    ///     Converts grouped elements into a dictionary of lists.
    /// </summary>
    /// <typeparam name="TKey">The type of group keys.</typeparam>
    /// <typeparam name="TValue">The type of group values.</typeparam>
    /// <param name="source">The groupings to convert.</param>
    /// <returns>A dictionary mapping each key to its group values.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static Dictionary<TKey, List<TValue>> ToDictionary<TKey, TValue>(
        this IEnumerable<IGrouping<TKey, TValue>> source
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(source);

        Dictionary<TKey, List<TValue>> result = [];
        foreach (IGrouping<TKey, TValue> group in source)
            result.Add(group.Key, [.. group]);

        return result;
    }

    /// <summary>
    ///     Flattens a sequence of sequences into a single sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequences.</typeparam>
    /// <param name="source">The nested sequence to flatten.</param>
    /// <returns>A sequence containing all inner elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static IEnumerable<T> Flatten<T>(this IEnumerable<IEnumerable<T>> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return FlattenIterator(source);
    }

    private static IEnumerable<T> FlattenIterator<T>(IEnumerable<IEnumerable<T>> source)
    {
        foreach (IEnumerable<T> inner in source)
        {
            foreach (T item in inner)
                yield return item;
        }
    }

    /// <summary>
    ///     Returns the zero-based index of the first element that satisfies the predicate.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="predicate">The predicate to match.</param>
    /// <returns>The index of the first match, or -1 when no element matches.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static int FirstIndexWhere<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        int index = 0;
        foreach (T item in source)
        {
            if (predicate(item))
                return index;

            index++;
        }

        return -1;
    }

    /// <summary>
    ///     Returns the zero-based index of the last element that satisfies the predicate.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to search.</param>
    /// <param name="predicate">The predicate to match.</param>
    /// <returns>The index of the last match, or -1 when no element matches.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static int LastIndexWhere<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        int index = 0;
        int result = -1;
        foreach (T item in source)
        {
            if (predicate(item))
                result = index;

            index++;
        }

        return result;
    }

    /// <summary>
    ///     Attempts to get the last element of the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="value">The last element when present; otherwise, the default value.</param>
    /// <returns><c>true</c> when the sequence contains an element; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static bool TryGetLast<T>(this IEnumerable<T> source, out T? value)
    {
        ArgumentNullException.ThrowIfNull(source);

        bool found = false;
        T? last = default;
        foreach (T item in source)
        {
            last = item;
            found = true;
        }

        value = last;
        return found;
    }

    /// <summary>
    ///     Attempts to get the last element that satisfies the predicate.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="predicate">The predicate to match.</param>
    /// <param name="value">The last matching element when present; otherwise, the default value.</param>
    /// <returns><c>true</c> when a matching element exists; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static bool TryGetLast<T>(
        this IEnumerable<T> source,
        Func<T, bool> predicate,
        out T? value
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        bool found = false;
        T? last = default;
        foreach (T item in source)
        {
            if (!predicate(item))
                continue;

            last = item;
            found = true;
        }

        value = last;
        return found;
    }

    /// <summary>
    ///     Attempts to get the only element that satisfies the predicate.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="predicate">The predicate to match.</param>
    /// <param name="value">The matching element when exactly one exists; otherwise, the default value.</param>
    /// <returns><c>true</c> when exactly one matching element exists; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static bool TryGetSingle<T>(
        this IEnumerable<T> source,
        Func<T, bool> predicate,
        out T? value
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        bool found = false;
        T? candidate = default;
        foreach (T item in source)
        {
            if (!predicate(item))
                continue;

            if (found)
            {
                value = default;
                return false;
            }

            candidate = item;
            found = true;
        }

        value = candidate;
        return found;
    }

    /// <summary>
    ///     Returns a one-based page of elements from the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to page.</param>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The elements in the requested page.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="pageNumber" /> or <paramref name="pageSize" /> is less than 1.
    /// </exception>
    public static IReadOnlyList<T> Page<T>(this IEnumerable<T> source, int pageNumber, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        long skip = (long) (pageNumber - 1) * pageSize;
        return source.Skip(skip > int.MaxValue ? int.MaxValue : (int) skip)
            .Take(pageSize)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    ///     Returns the largest elements from the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="count">The maximum number of elements to return.</param>
    /// <param name="comparer">An optional comparer.</param>
    /// <returns>The largest elements in descending order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static IReadOnlyList<T> Top<T>(
        this IEnumerable<T> source,
        int count,
        IComparer<T>? comparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (count == 0)
            return [];

        IComparer<T> actualComparer = comparer ?? Comparer<T>.Default;
        return source.OrderByDescending(item => item, actualComparer).Take(count).ToList().AsReadOnly();
    }

    /// <summary>
    ///     Returns the smallest elements from the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="count">The maximum number of elements to return.</param>
    /// <param name="comparer">An optional comparer.</param>
    /// <returns>The smallest elements in ascending order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static IReadOnlyList<T> Bottom<T>(
        this IEnumerable<T> source,
        int count,
        IComparer<T>? comparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (count == 0)
            return [];

        IComparer<T> actualComparer = comparer ?? Comparer<T>.Default;
        return source.OrderBy(item => item, actualComparer).Take(count).ToList().AsReadOnly();
    }

    /// <summary>
    ///     Returns the most frequent element in the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to inspect.</param>
    /// <param name="equalityComparer">An optional equality comparer.</param>
    /// <returns>The most frequent element, or the default value when the sequence is empty.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static T? Mode<T>(
        this IEnumerable<T> source,
        IEqualityComparer<T>? equalityComparer = null
    ) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(source);

        Dictionary<T, int> counts = new(equalityComparer ?? EqualityComparer<T>.Default);
        T? best = default;
        int bestCount = 0;
        foreach (T item in source)
        {
            int count = counts.TryGetValue(item, out int existing) ? existing + 1 : 1;
            counts[item] = count;
            if (count <= bestCount)
                continue;

            best = item;
            bestCount = count;
        }

        return best;
    }

    /// <summary>
    ///     Returns elements from the source excluding values present in the other sequence, preserving source duplicates.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequences.</typeparam>
    /// <param name="source">The source sequence.</param>
    /// <param name="other">The values to exclude.</param>
    /// <param name="equalityComparer">An optional equality comparer.</param>
    /// <returns>The filtered source elements.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="source" /> or <paramref name="other" /> is null.
    /// </exception>
    public static IReadOnlyList<T> ExceptWithDuplicates<T>(
        this IEnumerable<T> source,
        IEnumerable<T> other,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(other);

        HashSet<T> excluded = new(other, equalityComparer ?? EqualityComparer<T>.Default);
        List<T> result = [];
        foreach (T item in source)
        {
            if (!excluded.Contains(item))
                result.Add(item);
        }

        return result.AsReadOnly();
    }

    /// <summary>
    ///     Appends an element only when the condition is true.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The source sequence.</param>
    /// <param name="condition">The condition that enables appending.</param>
    /// <param name="item">The element to append.</param>
    /// <returns>The original sequence or a sequence with the appended element.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static IEnumerable<T> AppendIf<T>(this IEnumerable<T> source, bool condition, T item)
    {
        ArgumentNullException.ThrowIfNull(source);

        return condition ? source.Append(item) : source;
    }

    /// <summary>
    ///     Prepends an element only when the condition is true.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The source sequence.</param>
    /// <param name="condition">The condition that enables prepending.</param>
    /// <param name="item">The element to prepend.</param>
    /// <returns>The original sequence or a sequence with the prepended element.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static IEnumerable<T> PrependIf<T>(this IEnumerable<T> source, bool condition, T item)
    {
        ArgumentNullException.ThrowIfNull(source);

        return condition ? source.Prepend(item) : source;
    }

    /// <summary>
    ///     Converts an enumerator to an enumerable sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="enumerator">The enumerator to wrap.</param>
    /// <returns>A sequence yielding the remaining enumerator elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="enumerator" /> is null.</exception>
    public static IEnumerable<T> ToEnumerable<T>(this IEnumerator<T> enumerator)
    {
        ArgumentNullException.ThrowIfNull(enumerator);

        return ToEnumerableIterator(enumerator);
    }

    private static IEnumerable<T> ToEnumerableIterator<T>(IEnumerator<T> enumerator)
    {
        while (enumerator.MoveNext())
            yield return enumerator.Current;
    }

    /// <summary>
    ///     Repeats the sequence the specified number of times.
    /// </summary>
    /// <typeparam name="T">The type of elements in the sequence.</typeparam>
    /// <param name="source">The sequence to repeat.</param>
    /// <param name="count">The number of repetitions.</param>
    /// <returns>The repeated sequence.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static IEnumerable<T> Cycle<T>(this IEnumerable<T> source, int count)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        return CycleIterator(source, count);
    }

    private static IEnumerable<T> CycleIterator<T>(IEnumerable<T> source, int count)
    {
        for (int i = 0; i < count; i++)
        {
            foreach (T item in source)
                yield return item;
        }
    }
}