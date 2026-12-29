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

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for mutable collections, lists, queues, stacks, and observable collections.
/// </summary>
public static class CollectionExtensions
{
    /// <summary>
    ///     Adds all elements from the sequence to the collection.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="collection">The collection to update.</param>
    /// <param name="items">The elements to add.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="collection" /> or <paramref name="items" /> is null.
    /// </exception>
    public static void AddRange<T>(this ICollection<T> collection, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(items);

        foreach (T item in items)
            collection.Add(item);
    }

    /// <summary>
    ///     Adds an element when the condition is true.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="collection">The collection to update.</param>
    /// <param name="condition">The condition that enables adding.</param>
    /// <param name="item">The element to add.</param>
    /// <returns><c>true</c> when the element was added; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="collection" /> is null.</exception>
    public static bool AddIf<T>(this ICollection<T> collection, bool condition, T item)
    {
        ArgumentNullException.ThrowIfNull(collection);

        if (!condition)
            return false;

        collection.Add(item);
        return true;
    }

    /// <summary>
    ///     Adds an element only when an equal element is not already present.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="collection">The collection to update.</param>
    /// <param name="item">The element to add.</param>
    /// <param name="equalityComparer">An optional equality comparer.</param>
    /// <returns><c>true</c> when the element was added; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="collection" /> is null.</exception>
    public static bool AddIfNotContains<T>(
        this ICollection<T> collection,
        T item,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(collection);

        IEqualityComparer<T> comparer = equalityComparer ?? EqualityComparer<T>.Default;
        foreach (T existing in collection)
        {
            if (comparer.Equals(existing, item))
                return false;
        }

        collection.Add(item);
        return true;
    }

    /// <summary>
    ///     Clears the collection and adds all elements from the sequence.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="collection">The collection to replace.</param>
    /// <param name="items">The replacement elements.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="collection" /> or <paramref name="items" /> is null.
    /// </exception>
    public static void ClearAndAddRange<T>(this ICollection<T> collection, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(items);

        List<T> additions = [.. items];
        collection.Clear();
        foreach (T item in additions)
            collection.Add(item);
    }

    /// <summary>
    ///     Removes all specified elements from the collection.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="collection">The collection to update.</param>
    /// <param name="items">The elements to remove.</param>
    /// <returns>The number of removed elements.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="collection" /> or <paramref name="items" /> is null.
    /// </exception>
    public static int RemoveRange<T>(this ICollection<T> collection, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(items);

        int removed = 0;
        foreach (T item in items)
        {
            if (collection.Remove(item))
                removed++;
        }

        return removed;
    }

    /// <summary>
    ///     Removes all elements that satisfy the predicate from the collection.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="collection">The collection to update.</param>
    /// <param name="predicate">The predicate selecting elements to remove.</param>
    /// <returns>The number of removed elements.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="collection" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static int RemoveAll<T>(this ICollection<T> collection, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(predicate);

        List<T> itemsToRemove = [];
        foreach (T item in collection)
        {
            if (predicate(item))
                itemsToRemove.Add(item);
        }

        int removed = 0;
        foreach (T item in itemsToRemove)
        {
            if (collection.Remove(item))
                removed++;
        }

        return removed;
    }

    /// <summary>
    ///     Inserts an element at the beginning of the list.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="list">The list to update.</param>
    /// <param name="item">The element to insert.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="list" /> is null.</exception>
    public static void InsertFirst<T>(this IList<T> list, T item)
    {
        ArgumentNullException.ThrowIfNull(list);

        list.Insert(0, item);
    }

    /// <summary>
    ///     Inserts an element into a sorted list and returns its index.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="list">The sorted list to update.</param>
    /// <param name="item">The element to insert.</param>
    /// <param name="comparer">An optional comparer.</param>
    /// <returns>The index at which the element was inserted.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="list" /> is null.</exception>
    public static int InsertSorted<T>(
        this IList<T> list,
        T item,
        IComparer<T>? comparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(list);

        IComparer<T> actualComparer = comparer ?? Comparer<T>.Default;
        int index = 0;
        while (index < list.Count && actualComparer.Compare(list[index], item) <= 0)
            index++;

        list.Insert(index, item);
        return index;
    }

    /// <summary>
    ///     Removes the last element from the list.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="list">The list to update.</param>
    /// <returns><c>true</c> when an element was removed; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="list" /> is null.</exception>
    public static bool RemoveLast<T>(this IList<T> list)
    {
        ArgumentNullException.ThrowIfNull(list);

        if (list.Count == 0)
            return false;

        list.RemoveAt(list.Count - 1);
        return true;
    }

    /// <summary>
    ///     Replaces every occurrence of a value in the list.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="list">The list to update.</param>
    /// <param name="oldValue">The value to replace.</param>
    /// <param name="newValue">The replacement value.</param>
    /// <param name="equalityComparer">An optional equality comparer.</param>
    /// <returns>The number of replaced elements.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="list" /> is null.</exception>
    public static int ReplaceAll<T>(
        this IList<T> list,
        T oldValue,
        T newValue,
        IEqualityComparer<T>? equalityComparer = null
    )
    {
        ArgumentNullException.ThrowIfNull(list);

        IEqualityComparer<T> comparer = equalityComparer ?? EqualityComparer<T>.Default;
        int replacements = 0;
        for (int index = 0; index < list.Count; index++)
        {
            if (!comparer.Equals(list[index], oldValue))
                continue;

            list[index] = newValue;
            replacements++;
        }

        return replacements;
    }

    /// <summary>
    ///     Swaps two elements in the list.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="list">The list to update.</param>
    /// <param name="firstIndex">The first element index.</param>
    /// <param name="secondIndex">The second element index.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="list" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when either index is outside the list bounds.
    /// </exception>
    public static void Swap<T>(this IList<T> list, int firstIndex, int secondIndex)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentOutOfRangeException.ThrowIfNegative(firstIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(secondIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(firstIndex, list.Count);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(secondIndex, list.Count);

        (list[firstIndex], list[secondIndex]) = (list[secondIndex], list[firstIndex]);
    }

    /// <summary>
    ///     Removes an element by replacing it with the last element before removing the final slot.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="list">The unordered list to update.</param>
    /// <param name="index">The zero-based index to remove.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="list" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="index" /> is outside the list bounds.
    /// </exception>
    public static void RemoveAtFast<T>(this IList<T> list, int index)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, list.Count);

        int lastIndex = list.Count - 1;
        if (index != lastIndex)
            list[index] = list[lastIndex];

        list.RemoveAt(lastIndex);
    }

    /// <summary>
    ///     Selects a random element from the list.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="list">The list to inspect.</param>
    /// <param name="random">An optional random source.</param>
    /// <returns>The selected element, or the default value when the list is empty.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="list" /> is null.</exception>
    public static T? GetRandomItem<T>(this IList<T> list, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(list);

        if (list.Count == 0)
            return default;

        return list[(random ?? Random.Shared).Next(list.Count)];
    }

    /// <summary>
    ///     Enqueues all elements from the sequence into the queue.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="queue">The queue to update.</param>
    /// <param name="items">The elements to enqueue.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="queue" /> or <paramref name="items" /> is null.
    /// </exception>
    public static void EnqueueRange<T>(this Queue<T> queue, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(items);

        foreach (T item in items)
            queue.Enqueue(item);
    }

    /// <summary>
    ///     Dequeues elements while the predicate matches the front element.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="queue">The queue to update.</param>
    /// <param name="predicate">The predicate to test against the front element.</param>
    /// <returns>The dequeued elements.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="queue" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static IReadOnlyList<T> DequeueWhile<T>(this Queue<T> queue, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(predicate);

        List<T> result = [];
        while (queue.Count > 0 && predicate(queue.Peek()))
            result.Add(queue.Dequeue());

        return result.AsReadOnly();
    }

    /// <summary>
    ///     Pushes all elements from the sequence onto the stack.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="stack">The stack to update.</param>
    /// <param name="items">The elements to push.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="stack" /> or <paramref name="items" /> is null.
    /// </exception>
    public static void PushRange<T>(this Stack<T> stack, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(stack);
        ArgumentNullException.ThrowIfNull(items);

        foreach (T item in items)
            stack.Push(item);
    }

    /// <summary>
    ///     Pops elements while the predicate matches the top element.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="stack">The stack to update.</param>
    /// <param name="predicate">The predicate to test against the top element.</param>
    /// <returns>The popped elements.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="stack" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static IReadOnlyList<T> PopWhile<T>(this Stack<T> stack, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(stack);
        ArgumentNullException.ThrowIfNull(predicate);

        List<T> result = [];
        while (stack.Count > 0 && predicate(stack.Peek()))
            result.Add(stack.Pop());

        return result.AsReadOnly();
    }

    /// <summary>
    ///     Adds all elements from the sequence to an observable collection.
    /// </summary>
    /// <typeparam name="T">The type of elements.</typeparam>
    /// <param name="collection">The observable collection to update.</param>
    /// <param name="items">The elements to add.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="collection" /> or <paramref name="items" /> is null.
    /// </exception>
    public static void AddRange<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(items);

        foreach (T item in items)
            collection.Add(item);
    }
}