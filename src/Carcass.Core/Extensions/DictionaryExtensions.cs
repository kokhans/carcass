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
}