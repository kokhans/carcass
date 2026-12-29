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
///     Provides extension methods for dictionary operations.
/// </summary>
public static class DictionaryExtensions
{
    /// <summary>
    ///     Retrieves the value associated with the specified key or throws when the key is missing.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to search.</param>
    /// <param name="key">The key to locate.</param>
    /// <returns>The value associated with the key.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dictionary" /> is null.</exception>
    /// <exception cref="KeyNotFoundException">Thrown when the key is not present in the dictionary.</exception>
    public static TValue GetRequiredValue<TKey, TValue>(
        this IReadOnlyDictionary<TKey, TValue> dictionary,
        TKey key
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);

        if (dictionary.TryGetValue(key, out TValue? value))
            return value!;

        throw new KeyNotFoundException($"The key '{key}' was not present in the dictionary.");
    }

    /// <summary>
    ///     Adds or replaces the value associated with the specified key.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to update.</param>
    /// <param name="key">The key to add or update.</param>
    /// <param name="value">The value to associate with the key.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dictionary" /> is null.</exception>
    public static void AddOrUpdate<TKey, TValue>(
        this IDictionary<TKey, TValue> dictionary,
        TKey key,
        TValue value
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);

        dictionary[key] = value;
    }

    /// <summary>
    ///     Retrieves the existing value for a key or creates and stores a new value.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to inspect or update.</param>
    /// <param name="key">The key to locate.</param>
    /// <param name="valueFactory">The factory that creates a value when the key is missing.</param>
    /// <returns>The existing or newly created value.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="dictionary" /> or <paramref name="valueFactory" /> is null.
    /// </exception>
    public static TValue GetOrCreate<TKey, TValue>(
        this IDictionary<TKey, TValue> dictionary,
        TKey key,
        Func<TKey, TValue> valueFactory
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(valueFactory);

        if (dictionary.TryGetValue(key, out TValue? value))
            return value!;

        TValue created = valueFactory(key);
        dictionary.Add(key, created);
        return created;
    }

    /// <summary>
    ///     Increments an integer value for the specified key.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to update.</param>
    /// <param name="key">The key to increment.</param>
    /// <param name="amount">The amount to add.</param>
    /// <returns>The updated value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dictionary" /> is null.</exception>
    public static int Increment<TKey>(
        this IDictionary<TKey, int> dictionary,
        TKey key,
        int amount = 1
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);

        int updated = dictionary.TryGetValue(key, out int value) ? value + amount : amount;
        dictionary[key] = updated;
        return updated;
    }

    /// <summary>
    ///     Increments a 64-bit integer value for the specified key.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to update.</param>
    /// <param name="key">The key to increment.</param>
    /// <param name="amount">The amount to add.</param>
    /// <returns>The updated value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dictionary" /> is null.</exception>
    public static long Increment<TKey>(
        this IDictionary<TKey, long> dictionary,
        TKey key,
        long amount = 1
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);

        long updated = dictionary.TryGetValue(key, out long value) ? value + amount : amount;
        dictionary[key] = updated;
        return updated;
    }

    /// <summary>
    ///     Removes all entries whose key and value satisfy the predicate.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to update.</param>
    /// <param name="predicate">The predicate used to select entries to remove.</param>
    /// <returns>The number of removed entries.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="dictionary" /> or <paramref name="predicate" /> is null.
    /// </exception>
    public static int RemoveWhere<TKey, TValue>(
        this IDictionary<TKey, TValue> dictionary,
        Func<TKey, TValue, bool> predicate
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(predicate);

        List<TKey> keysToRemove = [];
        foreach (KeyValuePair<TKey, TValue> pair in dictionary)
        {
            if (predicate(pair.Key, pair.Value))
                keysToRemove.Add(pair.Key);
        }

        foreach (TKey key in keysToRemove)
            dictionary.Remove(key);

        return keysToRemove.Count;
    }

    /// <summary>
    ///     Removes all entries with keys from the specified sequence.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to update.</param>
    /// <param name="keys">The keys to remove.</param>
    /// <returns>The number of removed entries.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="dictionary" /> or <paramref name="keys" /> is null.
    /// </exception>
    public static int RemoveKeys<TKey, TValue>(
        this IDictionary<TKey, TValue> dictionary,
        IEnumerable<TKey> keys
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(keys);

        int removed = 0;
        foreach (TKey key in keys)
        {
            if (dictionary.Remove(key))
                removed++;
        }

        return removed;
    }

    /// <summary>
    ///     Merges entries into the target dictionary.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="target">The dictionary to update.</param>
    /// <param name="source">The entries to merge.</param>
    /// <param name="overwriteExisting">Whether existing values should be replaced.</param>
    /// <returns>The updated target dictionary.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="target" /> or <paramref name="source" /> is null.
    /// </exception>
    public static IDictionary<TKey, TValue> Merge<TKey, TValue>(
        this IDictionary<TKey, TValue> target,
        IEnumerable<KeyValuePair<TKey, TValue>> source,
        bool overwriteExisting = true
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(source);

        foreach (KeyValuePair<TKey, TValue> pair in source)
        {
            if (overwriteExisting || !target.ContainsKey(pair.Key))
                target[pair.Key] = pair.Value;
        }

        return target;
    }

    /// <summary>
    ///     Determines whether two dictionaries contain the same keys.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionaries.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionaries.</typeparam>
    /// <param name="left">The first dictionary.</param>
    /// <param name="right">The second dictionary.</param>
    /// <returns><c>true</c> when both dictionaries contain the same keys; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="left" /> or <paramref name="right" /> is null.
    /// </exception>
    public static bool ContainsSameKeys<TKey, TValue>(
        this IReadOnlyDictionary<TKey, TValue> left,
        IReadOnlyDictionary<TKey, TValue> right
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Count != right.Count)
            return false;

        foreach (TKey key in left.Keys)
        {
            if (!right.ContainsKey(key))
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Compares two dictionaries by keys and values.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionaries.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionaries.</typeparam>
    /// <param name="left">The first dictionary.</param>
    /// <param name="right">The second dictionary.</param>
    /// <param name="valueComparer">An optional comparer for values.</param>
    /// <returns><c>true</c> when both dictionaries contain equal entries; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="left" /> or <paramref name="right" /> is null.
    /// </exception>
    public static bool DictionaryEquals<TKey, TValue>(
        this IReadOnlyDictionary<TKey, TValue> left,
        IReadOnlyDictionary<TKey, TValue> right,
        IEqualityComparer<TValue>? valueComparer = null
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Count != right.Count)
            return false;

        IEqualityComparer<TValue> comparer = valueComparer ?? EqualityComparer<TValue>.Default;
        foreach (KeyValuePair<TKey, TValue> pair in left)
        {
            if (!right.TryGetValue(pair.Key, out TValue? value) || !comparer.Equals(pair.Value, value))
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Inverts the dictionary so values become keys.
    /// </summary>
    /// <typeparam name="TKey">The type of original keys.</typeparam>
    /// <typeparam name="TValue">The type of original values.</typeparam>
    /// <param name="source">The dictionary to invert.</param>
    /// <returns>A new dictionary mapping each value to its key.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the dictionary contains duplicate values.</exception>
    public static Dictionary<TValue, TKey> Invert<TKey, TValue>(
        this IReadOnlyDictionary<TKey, TValue> source
    ) where TKey : notnull where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(source);

        Dictionary<TValue, TKey> result = [];
        foreach (KeyValuePair<TKey, TValue> pair in source)
            result.Add(pair.Value, pair.Key);

        return result;
    }

    /// <summary>
    ///     Converts key-value pairs into a read-only dictionary.
    /// </summary>
    /// <typeparam name="TKey">The type of keys.</typeparam>
    /// <typeparam name="TValue">The type of values.</typeparam>
    /// <param name="source">The key-value pairs to convert.</param>
    /// <param name="overwriteDuplicates">Whether duplicate keys should replace earlier values.</param>
    /// <returns>A read-only dictionary containing the entries.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static IReadOnlyDictionary<TKey, TValue> ToReadOnlyDictionary<TKey, TValue>(
        this IEnumerable<KeyValuePair<TKey, TValue>> source,
        bool overwriteDuplicates = false
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(source);

        Dictionary<TKey, TValue> result = [];
        foreach (KeyValuePair<TKey, TValue> pair in source)
        {
            if (overwriteDuplicates)
                result[pair.Key] = pair.Value;
            else
                result.Add(pair.Key, pair.Value);
        }

        return new ReadOnlyDictionary<TKey, TValue>(result);
    }

    /// <summary>
    ///     Updates or creates a value using a factory that receives the existing value.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to update.</param>
    /// <param name="key">The key to update.</param>
    /// <param name="updateFactory">The factory receiving the existing value and producing the new value.</param>
    /// <returns>The updated value.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="dictionary" /> or <paramref name="updateFactory" /> is null.
    /// </exception>
    public static TValue AddOrUpdate<TKey, TValue>(
        this IDictionary<TKey, TValue> dictionary,
        TKey key,
        Func<TValue?, TValue> updateFactory
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(updateFactory);

        TValue updated = updateFactory(dictionary.TryGetValue(key, out TValue? existing) ? existing : default);
        dictionary[key] = updated;
        return updated;
    }

    /// <summary>
    ///     Determines whether the dictionary contains a value equal to the specified value.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to search.</param>
    /// <param name="value">The value to find.</param>
    /// <param name="valueComparer">An optional value comparer.</param>
    /// <returns><c>true</c> when any entry contains the value; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dictionary" /> is null.</exception>
    public static bool ContainsValue<TKey, TValue>(
        this IReadOnlyDictionary<TKey, TValue> dictionary,
        TValue value,
        IEqualityComparer<TValue>? valueComparer = null
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);

        IEqualityComparer<TValue> comparer = valueComparer ?? EqualityComparer<TValue>.Default;
        foreach (TValue existing in dictionary.Values)
        {
            if (comparer.Equals(existing, value))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Executes an action for each key-value pair in the dictionary.
    /// </summary>
    /// <typeparam name="TKey">The type of keys in the dictionary.</typeparam>
    /// <typeparam name="TValue">The type of values in the dictionary.</typeparam>
    /// <param name="dictionary">The dictionary to enumerate.</param>
    /// <param name="action">The action to execute.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="dictionary" /> or <paramref name="action" /> is null.
    /// </exception>
    public static void ForEach<TKey, TValue>(
        this IReadOnlyDictionary<TKey, TValue> dictionary,
        Action<TKey, TValue> action
    ) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(action);

        foreach (KeyValuePair<TKey, TValue> pair in dictionary)
            action(pair.Key, pair.Value);
    }
}