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

using System.Text;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides additional extension methods for inspecting, comparing, and formatting strings.
/// </summary>
public static partial class StringExtensions
{
    /// <summary>
    ///     Returns <c>null</c> when the value is null, empty, or contains only white-space characters.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns>The original value when it contains non-white-space characters; otherwise, <c>null</c>.</returns>
    public static string? NullIfWhiteSpace(this string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>
    ///     Compares two strings using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The first string to compare.</param>
    /// <param name="other">The second string to compare.</param>
    /// <returns><c>true</c> if both strings are equal ignoring case; otherwise, <c>false</c>.</returns>
    public static bool EqualsIgnoreCase(this string? value, string? other) =>
        string.Equals(value, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Determines whether the string contains the specified value using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="search">The value to find.</param>
    /// <returns><c>true</c> if the value contains the search text; otherwise, <c>false</c>.</returns>
    public static bool ContainsIgnoreCase(this string? value, string? search) =>
        value is not null &&
        search is not null &&
        value.Contains(search, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Determines whether the string starts with the specified prefix using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="prefix">The prefix to compare.</param>
    /// <returns><c>true</c> if the value starts with the prefix; otherwise, <c>false</c>.</returns>
    public static bool StartsWithIgnoreCase(this string? value, string? prefix) =>
        value is not null &&
        prefix is not null &&
        value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Determines whether the string ends with the specified suffix using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="suffix">The suffix to compare.</param>
    /// <returns><c>true</c> if the value ends with the suffix; otherwise, <c>false</c>.</returns>
    public static bool EndsWithIgnoreCase(this string? value, string? suffix) =>
        value is not null &&
        suffix is not null &&
        value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Truncates the string to the specified maximum length and appends a suffix when truncation occurs.
    /// </summary>
    /// <param name="value">The string to truncate.</param>
    /// <param name="maxLength">The maximum length of the returned string.</param>
    /// <param name="suffix">The suffix appended when the string is truncated.</param>
    /// <returns>
    ///     The original string when its length does not exceed <paramref name="maxLength" />; otherwise, the truncated
    ///     string. Returns <c>null</c> when <paramref name="value" /> is null.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="suffix" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxLength" /> is negative.</exception>
    public static string? Truncate(this string? value, int maxLength, string suffix = "...")
    {
        ArgumentNullException.ThrowIfNull(suffix);
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        if (value is null || value.Length <= maxLength)
            return value;

        if (maxLength <= suffix.Length)
            return value[..maxLength];

        return string.Concat(value.AsSpan(0, maxLength - suffix.Length), suffix);
    }

    /// <summary>
    ///     Removes all white-space characters from the string.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The string without white-space characters, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? RemoveWhitespace(this string? value)
    {
        if (value is null)
            return null;

        StringBuilder builder = new(value.Length);
        foreach (char character in value)
        {
            if (!char.IsWhiteSpace(character))
                builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Converts the string to kebab case using dashes between words.
    /// </summary>
    /// <param name="value">The string to convert.</param>
    /// <returns>
    ///     The kebab-case representation of the string, an empty string when no words are present, or the original value
    ///     when it is null or white-space.
    /// </returns>
    public static string? ToKebabCase(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        List<string> words = SplitWords(value);
        return words.Count == 0
            ? string.Empty
            : string.Join('-', words.Select(word => word.ToLowerInvariant()));
    }

    /// <summary>
    ///     Converts the string to Pascal case by capitalizing each word and removing separators.
    /// </summary>
    /// <param name="value">The string to convert.</param>
    /// <returns>
    ///     The Pascal-case representation of the string, an empty string when no words are present, or the original value
    ///     when it is null or white-space.
    /// </returns>
    public static string? ToPascalCase(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        List<string> words = SplitWords(value);
        if (words.Count == 0)
            return string.Empty;

        StringBuilder builder = new(value.Length);
        foreach (string word in words)
        {
            builder.Append(char.ToUpperInvariant(word[0]));
            if (word.Length > 1)
                builder.Append(word[1..].ToLowerInvariant());
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Converts the string to camel case by lowercasing the first word and capitalizing each following word.
    /// </summary>
    /// <param name="value">The string to convert.</param>
    /// <returns>
    ///     The camel-case representation of the string, an empty string when no words are present, or the original value
    ///     when it is null or white-space.
    /// </returns>
    public static string? ToCamelCase(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        List<string> words = SplitWords(value);
        if (words.Count == 0)
            return string.Empty;

        StringBuilder builder = new(value.Length);
        builder.Append(words[0].ToLowerInvariant());
        for (int i = 1; i < words.Count; i++)
        {
            string word = words[i];
            builder.Append(char.ToUpperInvariant(word[0]));
            if (word.Length > 1)
                builder.Append(word[1..].ToLowerInvariant());
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Masks all but the requested number of leading and trailing characters.
    /// </summary>
    /// <param name="value">The string to mask.</param>
    /// <param name="visiblePrefix">The number of characters to keep visible at the start.</param>
    /// <param name="visibleSuffix">The number of characters to keep visible at the end.</param>
    /// <param name="maskCharacter">The character used for masking.</param>
    /// <returns>
    ///     The masked string, an empty string when <paramref name="value" /> is empty, or <c>null</c> when
    ///     <paramref name="value" /> is null.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="visiblePrefix" /> or <paramref name="visibleSuffix" /> is negative.
    /// </exception>
    public static string? Mask(
        this string? value,
        int visiblePrefix = 0,
        int visibleSuffix = 0,
        char maskCharacter = '*'
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(visiblePrefix);
        ArgumentOutOfRangeException.ThrowIfNegative(visibleSuffix);

        if (string.IsNullOrEmpty(value))
            return value;

        if (visibleSuffix >= value.Length || visiblePrefix >= value.Length - visibleSuffix)
            return new string(maskCharacter, value.Length);

        string suffix = visibleSuffix == 0 ? string.Empty : value[^visibleSuffix..];
        return string.Concat(
            value.AsSpan(0, visiblePrefix),
            new string(maskCharacter, value.Length - visiblePrefix - visibleSuffix),
            suffix
        );
    }

    private static List<string> SplitWords(string value)
    {
        List<string> words = [];
        StringBuilder current = new();

        for (int i = 0; i < value.Length; i++)
        {
            char character = value[i];
            if (!char.IsLetterOrDigit(character))
            {
                FlushCurrentWord();
                continue;
            }

            if (char.IsUpper(character) && current.Length > 0)
            {
                char previous = value[i - 1];
                bool nextIsLower = i + 1 < value.Length && char.IsLower(value[i + 1]);
                if (char.IsLower(previous) || char.IsDigit(previous) || nextIsLower)
                    FlushCurrentWord();
            }

            current.Append(character);
        }

        FlushCurrentWord();

        return words;

        void FlushCurrentWord()
        {
            if (current.Length == 0)
                return;

            words.Add(current.ToString());
            current.Clear();
        }
    }
}