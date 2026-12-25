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

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for inspecting, comparing, converting, and formatting strings.
/// </summary>
public static class StringExtensions
{
    private static readonly Regex RemoveLeadingUnderscoreRegex =
        new("^_+", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    private static readonly Regex AcronymToSnakeCaseRegex =
        new("([A-Z]+)([A-Z][a-z])", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    private static readonly Regex CamelToSnakeCaseRegex =
        new("([a-z0-9])([A-Z])", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    private static readonly Regex CapitalizedWordsRegex =
        new("([A-Z][a-z]+)", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    private static readonly Regex HtmlTagRegex =
        new("<[^>]+>", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    /// <summary>
    ///     Converts the input string to its ASCII representation by replacing accented and special characters
    ///     with their closest ASCII equivalents.
    /// </summary>
    /// <param name="value">The input string to be converted. Can be null or empty.</param>
    /// <returns>The ASCII representation of the input string, or null if the input is null.</returns>
    public static string? ToAscii(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        StringBuilder builder = new(value.Length);
        foreach (char character in value)
            builder.Append(character.ToAscii());

        return builder.ToString();
    }

    /// <summary>
    ///     Splits a string into its constituent words based on capitalization, where each capitalized segment becomes a
    ///     separate word.
    /// </summary>
    /// <param name="value">The input string to be split. Can be null or empty.</param>
    /// <returns>
    ///     An enumerable collection of strings containing the words extracted from the input string, or an empty
    ///     enumeration if the input is null or empty.
    /// </returns>
    /// <exception cref="RegexMatchTimeoutException">Thrown if a regular expression match exceeds its timeout interval.</exception>
    public static IEnumerable<string> SplitCapitalizedWords(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            yield break;

        foreach (Match match in CapitalizedWordsRegex.Matches(value))
            yield return match.Value;
    }

    /// <summary>
    ///     Converts the first letter of the input string to uppercase and converts the remaining characters to lowercase.
    /// </summary>
    /// <param name="value">The input string to modify. If the string is null or empty, it is returned as is.</param>
    /// <returns>
    ///     A string with the first letter converted to uppercase and the remaining characters converted to lowercase.
    ///     Returns null if the input is null, or returns the original string if it is empty.
    /// </returns>
    public static string? ToUpperFirstLetter(this string? value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return char.ToUpperInvariant(value[0]) + value[1..].ToLowerInvariant();
    }

    /// <summary>
    ///     Converts the first letter of the given string to lowercase while keeping the rest of the string unchanged.
    /// </summary>
    /// <param name="value">The input string to process. Can be null or empty.</param>
    /// <returns>
    ///     A new string with the first letter converted to lowercase if applicable.
    ///     Returns the original string if it is null or empty.
    /// </returns>
    public static string? ToLowerFirstLetter(this string? value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return char.ToLowerInvariant(value[0]) + value[1..];
    }

    /// <summary>
    ///     Converts a string to snake_case format by replacing camelCase or PascalCase patterns with underscores between
    ///     words.
    /// </summary>
    /// <param name="value">
    ///     The input string to convert. If the input is null or consists solely of white-space characters, it
    ///     is returned unchanged.
    /// </param>
    /// <returns>
    ///     A new string in snake_case format, or the original value if it was null or empty.
    /// </returns>
    public static string? ToSnakeCase(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        string result = RemoveLeadingUnderscoreRegex.Replace(value, string.Empty);
        result = AcronymToSnakeCaseRegex.Replace(result, "$1_$2");
        result = CamelToSnakeCaseRegex.Replace(result, "$1_$2");

        return result.ToLowerInvariant();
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
    ///     Converts the string to title case using the invariant culture.
    /// </summary>
    /// <param name="value">The string to convert.</param>
    /// <returns>The title-cased string, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? ToTitleCase(this string? value) =>
        value is null
            ? null
            : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.ToLowerInvariant());

    /// <summary>
    ///     Converts a word-based identifier into a display name with spaces between words.
    /// </summary>
    /// <param name="value">The string to convert.</param>
    /// <returns>
    ///     The words separated by spaces, an empty string when no words are present, or the original value when it is null
    ///     or white-space.
    /// </returns>
    public static string? ToDisplayName(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        List<string> words = SplitWords(value);
        return words.Count == 0 ? string.Empty : string.Join(' ', words);
    }

    /// <summary>
    ///     Appends a trailing slash to the input string if it does not already end with one.
    /// </summary>
    /// <param name="value">The input string to process. Can be null or empty.</param>
    /// <returns>
    ///     The input string with a trailing slash appended, or the original string if it already ends with a slash, or
    ///     <c>null</c> if the input is null or white-space.
    /// </returns>
    public static string? AppendTrailingSlash(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        return value.EndsWith('/')
            ? value
            : $"{value}/";
    }

    /// <summary>
    ///     Removes trailing slash characters from the end of the string.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The string without trailing slashes, or the original value when it is null or white-space.</returns>
    public static string? TrimTrailingSlash(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        return value.TrimEnd('/');
    }

    /// <summary>
    ///     Converts a list of strings into a single comma-separated string.
    /// </summary>
    /// <param name="source">The list of strings to be joined. Can be null or empty.</param>
    /// <returns>
    ///     A comma-separated string representation of the list, or <c>null</c> if the input is null or empty.
    /// </returns>
    public static string? ToCommaSeparated(this IList<string>? source)
    {
        if (source is null || source.Count == 0)
            return null;

        return string.Join(",", source);
    }

    /// <summary>
    ///     Converts the input string into a URL-friendly slug, enforcing lowercased alphanumeric characters separated by
    ///     dashes.
    /// </summary>
    /// <param name="value">The input string to be converted into a slug. Can be null or empty.</param>
    /// <param name="maxLength">The maximum allowed length for the slug. Defaults to 128.</param>
    /// <returns>
    ///     The slugified version of the input string. Returns <c>null</c> if the input is null or white-space.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown if the provided <paramref name="maxLength" /> is less than 1.
    /// </exception>
    public static string? ToSlug(this string? value, int maxLength = 128)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 1);

        if (string.IsNullOrWhiteSpace(value))
            return value;

        int length = value.Length;
        bool prevDash = false;
        StringBuilder builder = new(Math.Min(length, maxLength));

        for (int i = 0; i < length; i++)
        {
            if (builder.Length >= maxLength)
                break;

            char character = value[i];
            switch (character)
            {
                case >= 'a' and <= 'z':
                case >= '0' and <= '9':
                    builder.Append(character);
                    prevDash = false;
                    break;
                case >= 'A' and <= 'Z':
                    builder.Append((char) (character | 32));
                    prevDash = false;
                    break;
                case ' ' or ',' or '.' or '/' or '\\' or '-' or '_' or '=':
                {
                    if (!prevDash && builder.Length > 0 && builder.Length < maxLength)
                    {
                        builder.Append('-');
                        prevDash = true;
                    }

                    break;
                }
                default:
                {
                    if (character >= 128)
                    {
                        string ascii = character.ToAscii();
                        foreach (char asciiCharacter in ascii)
                        {
                            if (builder.Length >= maxLength)
                                break;
                            builder.Append(asciiCharacter);
                        }

                        if (ascii.Length > 0)
                            prevDash = false;
                    }

                    break;
                }
            }
        }

        return prevDash ? builder.ToString()[..(builder.Length - 1)] : builder.ToString();
    }

    /// <summary>
    ///     Determines whether the string is null or empty.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string is null or empty; otherwise, <c>false</c>.</returns>
    public static bool IsNullOrEmpty(this string? value) =>
        string.IsNullOrEmpty(value);

    /// <summary>
    ///     Determines whether the string is null, empty, or contains only white-space characters.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string is null or white-space; otherwise, <c>false</c>.</returns>
    public static bool IsNullOrWhiteSpace(this string? value) =>
        string.IsNullOrWhiteSpace(value);

    /// <summary>
    ///     Determines whether the string is not null and not empty.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string contains at least one character; otherwise, <c>false</c>.</returns>
    public static bool IsNotNullOrEmpty(this string? value) =>
        !string.IsNullOrEmpty(value);

    /// <summary>
    ///     Determines whether the string is not null and not white-space.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string contains non-white-space characters; otherwise, <c>false</c>.</returns>
    public static bool IsNotNullOrWhiteSpace(this string? value) =>
        !string.IsNullOrWhiteSpace(value);

    /// <summary>
    ///     Returns <c>null</c> when the value is null or empty.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns>The original value when non-empty; otherwise, <c>null</c>.</returns>
    public static string? NullIfEmpty(this string? value) =>
        string.IsNullOrEmpty(value) ? null : value;

    /// <summary>
    ///     Returns <c>null</c> when the value is null, empty, or contains only white-space characters.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns>The original value when it contains non-white-space characters; otherwise, <c>null</c>.</returns>
    public static string? NullIfWhiteSpace(this string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>
    ///     Returns a fallback value when the string is null or empty.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="defaultValue">The fallback value.</param>
    /// <returns>The original value when non-empty; otherwise, <paramref name="defaultValue" />.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="defaultValue" /> is null.</exception>
    public static string DefaultIfNullOrEmpty(this string? value, string defaultValue)
    {
        ArgumentNullException.ThrowIfNull(defaultValue);

        return string.IsNullOrEmpty(value) ? defaultValue : value;
    }

    /// <summary>
    ///     Returns a fallback value when the string is null, empty, or white-space.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="defaultValue">The fallback value.</param>
    /// <returns>The original value when non-white-space; otherwise, <paramref name="defaultValue" />.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="defaultValue" /> is null.</exception>
    public static string DefaultIfNullOrWhiteSpace(this string? value, string defaultValue)
    {
        ArgumentNullException.ThrowIfNull(defaultValue);

        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    /// <summary>
    ///     Returns the string when it is not null or white-space; otherwise, returns the fallback value.
    /// </summary>
    /// <param name="value">The primary string.</param>
    /// <param name="fallback">The fallback string.</param>
    /// <returns>The primary string when it contains non-white-space characters; otherwise, <paramref name="fallback" />.</returns>
    public static string? Or(this string? value, string? fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;

    /// <summary>
    ///     Compares two strings using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The first string to compare.</param>
    /// <param name="other">The second string to compare.</param>
    /// <returns><c>true</c> if both strings are equal ignoring case; otherwise, <c>false</c>.</returns>
    public static bool EqualsIgnoreCase(this string? value, string? other) =>
        string.Equals(value, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Determines whether the string equals any of the specified values using ordinal comparison.
    /// </summary>
    /// <param name="value">The string to compare.</param>
    /// <param name="values">The candidate values.</param>
    /// <returns><c>true</c> when any candidate equals the string; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool EqualsAny(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        foreach (string? candidate in values)
        {
            if (string.Equals(value, candidate, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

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
    ///     Determines whether the string contains any of the specified values using ordinal comparison.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="values">The values to find.</param>
    /// <returns><c>true</c> when at least one value is contained; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool ContainsAny(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (value is null)
            return false;

        foreach (string? candidate in values)
        {
            if (candidate is not null && value.Contains(candidate, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the string contains all of the specified values using ordinal comparison.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="values">The values to find.</param>
    /// <returns><c>true</c> when every non-null value is contained; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool ContainsAll(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (value is null)
            return false;

        foreach (string? candidate in values)
        {
            if (candidate is not null && !value.Contains(candidate, StringComparison.Ordinal))
                return false;
        }

        return true;
    }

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
    ///     Replaces all occurrences of a substring using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The string to update.</param>
    /// <param name="oldValue">The substring to replace.</param>
    /// <param name="newValue">The replacement string.</param>
    /// <returns>
    ///     The updated string, or the original value when <paramref name="value" /> is null or <paramref name="oldValue" />
    ///     is null or empty.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="newValue" /> is null.</exception>
    public static string? ReplaceIgnoreCase(this string? value, string? oldValue, string newValue)
    {
        ArgumentNullException.ThrowIfNull(newValue);

        if (value is null || string.IsNullOrEmpty(oldValue))
            return value;

        int searchIndex = 0;
        int matchIndex = value.IndexOf(oldValue, searchIndex, StringComparison.OrdinalIgnoreCase);
        if (matchIndex < 0)
            return value;

        StringBuilder builder = new(value.Length);
        while (matchIndex >= 0)
        {
            builder.Append(value, searchIndex, matchIndex - searchIndex);
            builder.Append(newValue);
            searchIndex = matchIndex + oldValue.Length;
            matchIndex = searchIndex < value.Length
                ? value.IndexOf(oldValue, searchIndex, StringComparison.OrdinalIgnoreCase)
                : -1;
        }

        builder.Append(value, searchIndex, value.Length - searchIndex);
        return builder.ToString();
    }

    /// <summary>
    ///     Removes the specified prefix from the start of the string when it is present.
    /// </summary>
    /// <param name="value">The string to update.</param>
    /// <param name="prefix">The prefix to remove.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>The string without the prefix, or the original value when the prefix is absent.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="prefix" /> is null.</exception>
    public static string? RemovePrefix(
        this string? value,
        string prefix,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(prefix);

        if (value is null || !value.StartsWith(prefix, comparison))
            return value;

        return value[prefix.Length..];
    }

    /// <summary>
    ///     Removes the specified suffix from the end of the string when it is present.
    /// </summary>
    /// <param name="value">The string to update.</param>
    /// <param name="suffix">The suffix to remove.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>The string without the suffix, or the original value when the suffix is absent.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="suffix" /> is null.</exception>
    public static string? RemoveSuffix(
        this string? value,
        string suffix,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(suffix);

        if (value is null || !value.EndsWith(suffix, comparison))
            return value;

        return value[..^suffix.Length];
    }

    /// <summary>
    ///     Returns the substring to the left of the first occurrence of a delimiter.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="delimiter">The delimiter to locate.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>
    ///     The part before the delimiter, the original value when the delimiter is absent, or <c>null</c> when the value
    ///     is null.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="delimiter" /> is null.</exception>
    public static string? LeftOf(
        this string? value,
        string delimiter,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(delimiter);

        if (value is null)
            return null;

        int index = value.IndexOf(delimiter, comparison);
        return index < 0 ? value : value[..index];
    }

    /// <summary>
    ///     Returns the substring after the first occurrence of a delimiter.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="delimiter">The delimiter to locate.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>
    ///     The part after the delimiter, an empty string when the delimiter is absent, or <c>null</c> when the value is
    ///     null.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="delimiter" /> is null.</exception>
    public static string? RightOf(
        this string? value,
        string delimiter,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(delimiter);

        if (value is null)
            return null;

        int index = value.IndexOf(delimiter, comparison);
        return index < 0 ? string.Empty : value[(index + delimiter.Length)..];
    }

    /// <summary>
    ///     Extracts the substring between two delimiters.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="left">The opening delimiter.</param>
    /// <param name="right">The closing delimiter.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>The substring between the delimiters, or <c>null</c> when the delimiters are not found.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="left" /> or <paramref name="right" /> is null.
    /// </exception>
    public static string? Between(
        this string? value,
        string left,
        string right,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (value is null)
            return null;

        int startIndex = value.IndexOf(left, comparison);
        if (startIndex < 0)
            return null;

        startIndex += left.Length;
        int endIndex = value.IndexOf(right, startIndex, comparison);
        return endIndex < 0 ? null : value[startIndex..endIndex];
    }

    /// <summary>
    ///     Returns the first characters of the string without exceeding its length.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="length">The maximum number of characters to return.</param>
    /// <returns>The leading characters, an empty string for zero length, or the original value when it is null.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="length" /> is negative.</exception>
    public static string? Left(this string? value, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        if (value is null)
            return null;

        return value.Length <= length ? value : value[..length];
    }

    /// <summary>
    ///     Returns the last characters of the string without exceeding its length.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="length">The maximum number of characters to return.</param>
    /// <returns>The trailing characters, an empty string for zero length, or the original value when it is null.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="length" /> is negative.</exception>
    public static string? Right(this string? value, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        if (value is null)
            return null;

        return value.Length <= length ? value : value[^length..];
    }

    /// <summary>
    ///     Returns a substring of the specified length starting at the given index.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="startIndex">The zero-based starting index.</param>
    /// <param name="length">The maximum number of characters to return.</param>
    /// <returns>The requested substring, or the original value when it is null.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="startIndex" /> or <paramref name="length" /> is negative.
    /// </exception>
    public static string? Mid(this string? value, int startIndex, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(startIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        if (value is null)
            return null;

        if (startIndex >= value.Length || length == 0)
            return string.Empty;

        int available = Math.Min(length, value.Length - startIndex);
        return value.Substring(startIndex, available);
    }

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
    ///     Truncates the string from the center while retaining the beginning and end.
    /// </summary>
    /// <param name="value">The string to truncate.</param>
    /// <param name="maxLength">The maximum length of the returned string.</param>
    /// <param name="suffix">The replacement placed in the center.</param>
    /// <returns>
    ///     The original string when it fits, the center-truncated string, or <c>null</c> when the value is null.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="suffix" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxLength" /> is negative.</exception>
    public static string? InnerTruncate(this string? value, int maxLength, string suffix = "...")
    {
        ArgumentNullException.ThrowIfNull(suffix);
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        if (value is null || value.Length <= maxLength)
            return value;

        if (maxLength <= suffix.Length)
            return value[..maxLength];

        int remaining = maxLength - suffix.Length;
        int leftLength = (remaining + 1) / 2;
        int rightLength = remaining - leftLength;
        return string.Concat(
            value.AsSpan(0, leftLength),
            suffix,
            rightLength == 0 ? ReadOnlySpan<char>.Empty : value.AsSpan(value.Length - rightLength, rightLength)
        );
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
    ///     Reverses the order of characters in the string.
    /// </summary>
    /// <param name="value">The string to reverse.</param>
    /// <returns>The reversed string, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? Reverse(this string? value)
    {
        if (value is null)
            return null;

        char[] characters = value.ToCharArray();
        Array.Reverse(characters);
        return new string(characters);
    }

    /// <summary>
    ///     Reverses the order of white-space-separated words in the string.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The string with words in reverse order, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? ReverseWords(this string? value)
    {
        if (value is null)
            return null;

        string[] words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Array.Reverse(words);
        return string.Join(' ', words);
    }

    /// <summary>
    ///     Counts white-space-separated words in the string.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns>The number of words, or zero when the string is null or white-space.</returns>
    public static int WordCount(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        int count = 0;
        bool inWord = false;
        foreach (char character in value)
        {
            if (char.IsWhiteSpace(character))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                inWord = true;
                count++;
            }
        }

        return count;
    }

    /// <summary>
    ///     Repeats the string the specified number of times.
    /// </summary>
    /// <param name="value">The string to repeat.</param>
    /// <param name="count">The number of repetitions.</param>
    /// <returns>The repeated string, or <c>null</c> when <paramref name="value" /> is null.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static string? Repeat(this string? value, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (value is null || count == 0 || value.Length == 0)
            return value is null ? null : string.Empty;

        if (count == 1)
            return value;

        StringBuilder builder = new(value.Length * count);
        for (int i = 0; i < count; i++)
            builder.Append(value);

        return builder.ToString();
    }

    /// <summary>
    ///     Determines whether the string is a palindrome.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="ignoreCase">Whether to ignore character case.</param>
    /// <returns>
    ///     <c>true</c> when the string reads the same forwards and backwards; otherwise, <c>false</c>. Returns
    ///     <c>false</c> for null.
    /// </returns>
    public static bool IsPalindrome(this string? value, bool ignoreCase = true)
    {
        if (value is null)
            return false;

        int left = 0;
        int right = value.Length - 1;
        while (left < right)
        {
            char leftCharacter = value[left];
            char rightCharacter = value[right];
            if (char.IsWhiteSpace(leftCharacter))
            {
                left++;
                continue;
            }

            if (char.IsWhiteSpace(rightCharacter))
            {
                right--;
                continue;
            }

            if (ignoreCase)
            {
                leftCharacter = char.ToLowerInvariant(leftCharacter);
                rightCharacter = char.ToLowerInvariant(rightCharacter);
            }

            if (leftCharacter != rightCharacter)
                return false;

            left++;
            right--;
        }

        return true;
    }

    /// <summary>
    ///     Determines whether the string represents a numeric value.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string parses as a decimal number; otherwise, <c>false</c>.</returns>
    public static bool IsNumeric(this string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _);

    /// <summary>
    ///     Determines whether the string represents an integer value.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string parses as a 64-bit integer; otherwise, <c>false</c>.</returns>
    public static bool IsInteger(this string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);

    /// <summary>
    ///     Determines whether the string represents a Boolean value.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string parses as a Boolean; otherwise, <c>false</c>.</returns>
    public static bool IsBoolean(this string? value) =>
        bool.TryParse(value, out _);

    /// <summary>
    ///     Determines whether the string represents a GUID.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string parses as a GUID; otherwise, <c>false</c>.</returns>
    public static bool IsGuid(this string? value) =>
        Guid.TryParse(value, out _);

    /// <summary>
    ///     Determines whether the string represents a date and time.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string parses as a date and time; otherwise, <c>false</c>.</returns>
    public static bool IsDateTime(this string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _);

    /// <summary>
    ///     Determines whether the string represents an absolute URI.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string is an absolute URI; otherwise, <c>false</c>.</returns>
    public static bool IsValidUri(this string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) &&
        !string.Equals(uri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Converts the string to a 32-bit integer or returns a fallback value.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <returns>The parsed integer or <paramref name="defaultValue" />.</returns>
    public static int ToInt32(this string? value, int defaultValue = 0) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result)
            ? result
            : defaultValue;

    /// <summary>
    ///     Converts the string to a 64-bit integer or returns a fallback value.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <returns>The parsed integer or <paramref name="defaultValue" />.</returns>
    public static long ToInt64(this string? value, long defaultValue = 0) =>
        long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long result)
            ? result
            : defaultValue;

    /// <summary>
    ///     Converts the string to a decimal value or returns a fallback value.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <returns>The parsed decimal or <paramref name="defaultValue" />.</returns>
    public static decimal ToDecimal(this string? value, decimal defaultValue = 0m) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal result)
            ? result
            : defaultValue;

    /// <summary>
    ///     Converts the string to a double-precision value or returns a fallback value.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <returns>The parsed double or <paramref name="defaultValue" />.</returns>
    public static double ToDouble(this string? value, double defaultValue = 0d) =>
        double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture,
            out double result)
            ? result
            : defaultValue;

    /// <summary>
    ///     Converts the string to a Boolean value or returns a fallback value.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <returns>The parsed Boolean or <paramref name="defaultValue" />.</returns>
    public static bool ToBoolean(this string? value, bool defaultValue = false) =>
        bool.TryParse(value, out bool result) ? result : defaultValue;

    /// <summary>
    ///     Converts the string to a date and time or returns a fallback value.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <returns>The parsed date and time or <paramref name="defaultValue" />.</returns>
    public static DateTime ToDateTime(this string? value, DateTime defaultValue = default) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime result)
            ? result
            : defaultValue;

    /// <summary>
    ///     Converts the string to a GUID or returns <see cref="Guid.Empty" />.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <returns>The parsed GUID or <see cref="Guid.Empty" />.</returns>
    public static Guid ToGuid(this string? value) =>
        Guid.TryParse(value, out Guid result) ? result : Guid.Empty;

    /// <summary>
    ///     Converts the string to a UTF-8 byte array.
    /// </summary>
    /// <param name="value">The string to encode.</param>
    /// <returns>The UTF-8 bytes, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static byte[]? ToUtf8Bytes(this string? value) =>
        value is null ? null : Encoding.UTF8.GetBytes(value);

    /// <summary>
    ///     Converts the string to a read-only memory stream containing UTF-8 bytes.
    /// </summary>
    /// <param name="value">The string to encode.</param>
    /// <returns>The memory stream, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static MemoryStream? ToMemoryStream(this string? value) =>
        value is null
            ? null
            : new MemoryStream(Encoding.UTF8.GetBytes(value), writable: false);

    /// <summary>
    ///     Encodes the string as a Base64 string using UTF-8.
    /// </summary>
    /// <param name="value">The string to encode.</param>
    /// <returns>The Base64 representation, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? ToBase64(this string? value) =>
        value is null ? null : Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

    /// <summary>
    ///     Decodes a Base64 string using UTF-8.
    /// </summary>
    /// <param name="value">The Base64 string to decode.</param>
    /// <returns>The decoded string, or <c>null</c> when <paramref name="value" /> is null.</returns>
    /// <exception cref="FormatException">Thrown when the input is not a valid Base64 string.</exception>
    public static string? FromBase64(this string? value) =>
        value is null ? null : Encoding.UTF8.GetString(Convert.FromBase64String(value));

    /// <summary>
    ///     Attempts to decode a Base64 string using UTF-8.
    /// </summary>
    /// <param name="value">The Base64 string to decode.</param>
    /// <param name="decoded">The decoded string when successful; otherwise, <c>null</c>.</param>
    /// <returns><c>true</c> when decoding succeeds; otherwise, <c>false</c>.</returns>
    public static bool TryFromBase64(this string? value, out string? decoded)
    {
        if (value is null)
        {
            decoded = null;
            return false;
        }

        try
        {
            decoded = Encoding.UTF8.GetString(Convert.FromBase64String(value));
            return true;
        }
        catch (FormatException)
        {
            decoded = null;
            return false;
        }
    }

    /// <summary>
    ///     Computes the SHA-256 hash of the UTF-8 encoded string.
    /// </summary>
    /// <param name="value">The string to hash.</param>
    /// <returns>The lowercase hexadecimal hash, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? ComputeSha256(this string? value)
    {
        if (value is null)
            return null;

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    ///     Removes HTML tags from the string.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The string without HTML tags, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? StripHtmlTags(this string? value) =>
        value is null ? null : HtmlTagRegex.Replace(value, string.Empty);

    /// <summary>
    ///     Splits the string into lines using LF, CRLF, and CR line endings.
    /// </summary>
    /// <param name="value">The string to split.</param>
    /// <returns>The lines, or an empty list when the string is null or empty.</returns>
    public static IReadOnlyList<string> SplitLines(this string? value)
    {
        if (string.IsNullOrEmpty(value))
            return [];

        return value
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');
    }

    /// <summary>
    ///     Splits the string into chunks of the specified maximum length.
    /// </summary>
    /// <param name="value">The string to split.</param>
    /// <param name="chunkSize">The maximum size of each chunk.</param>
    /// <returns>The chunks, or an empty list when the string is null or empty.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="chunkSize" /> is less than 1.</exception>
    public static IReadOnlyList<string> SplitIntoChunks(this string? value, int chunkSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(chunkSize, 1);

        if (string.IsNullOrEmpty(value))
            return [];

        List<string> chunks = new((value.Length + chunkSize - 1) / chunkSize);
        for (int index = 0; index < value.Length; index += chunkSize)
            chunks.Add(value.Substring(index, Math.Min(chunkSize, value.Length - index)));

        return chunks;
    }

    /// <summary>
    ///     Normalizes line endings to the specified newline sequence.
    /// </summary>
    /// <param name="value">The string to normalize.</param>
    /// <param name="newLine">The line ending to use. Defaults to <c>\n</c>.</param>
    /// <returns>The normalized string, or <c>null</c> when <paramref name="value" /> is null.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="newLine" /> is null.</exception>
    public static string? NormalizeLineEndings(this string? value, string newLine = "\n")
    {
        ArgumentNullException.ThrowIfNull(newLine);

        if (value is null)
            return null;

        return value
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", newLine, StringComparison.Ordinal);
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

    /// <summary>
    ///     Determines whether the string starts with any of the specified prefixes using ordinal comparison.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="values">The candidate prefixes.</param>
    /// <returns><c>true</c> when any prefix matches; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool StartsWithAny(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (value is null)
            return false;

        foreach (string? candidate in values)
        {
            if (candidate is not null && value.StartsWith(candidate, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the string starts with any of the specified prefixes ignoring case.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="values">The candidate prefixes.</param>
    /// <returns><c>true</c> when any prefix matches ignoring case; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool StartsWithAnyIgnoreCase(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (value is null)
            return false;

        foreach (string? candidate in values)
        {
            if (candidate is not null && value.StartsWith(candidate, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the string ends with any of the specified suffixes using ordinal comparison.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="values">The candidate suffixes.</param>
    /// <returns><c>true</c> when any suffix matches; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool EndsWithAny(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (value is null)
            return false;

        foreach (string? candidate in values)
        {
            if (candidate is not null && value.EndsWith(candidate, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the string ends with any of the specified suffixes ignoring case.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <param name="values">The candidate suffixes.</param>
    /// <returns><c>true</c> when any suffix matches ignoring case; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool EndsWithAnyIgnoreCase(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (value is null)
            return false;

        foreach (string? candidate in values)
        {
            if (candidate is not null && value.EndsWith(candidate, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the string equals any specified value using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The string to compare.</param>
    /// <param name="values">The candidate values.</param>
    /// <returns><c>true</c> when any value matches ignoring case; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool EqualsAnyIgnoreCase(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        foreach (string? candidate in values)
        {
            if (string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the string contains any specified value using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="values">The values to find.</param>
    /// <returns><c>true</c> when any value is contained ignoring case; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool ContainsAnyIgnoreCase(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (value is null)
            return false;

        foreach (string? candidate in values)
        {
            if (candidate is not null && value.Contains(candidate, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the string contains all specified values using a case-insensitive ordinal comparison.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="values">The values to find.</param>
    /// <returns><c>true</c> when every non-null value is contained ignoring case; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool ContainsAllIgnoreCase(this string? value, params string?[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (value is null)
            return false;

        foreach (string? candidate in values)
        {
            if (candidate is not null && !value.Contains(candidate, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Counts non-overlapping occurrences of the substring.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="substring">The substring to find.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>The number of occurrences.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="substring" /> is null.</exception>
    public static int CountOccurrences(
        this string? value,
        string substring,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(substring);

        if (value is null || substring.Length == 0)
            return 0;

        int count = 0;
        int index = 0;
        while (index <= value.Length - substring.Length)
        {
            int foundIndex = value.IndexOf(substring, index, comparison);
            if (foundIndex < 0)
                break;

            count++;
            index = foundIndex + substring.Length;
        }

        return count;
    }

    /// <summary>
    ///     Determines whether the substring occurs more than once.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="substring">The substring to find.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns><c>true</c> when multiple occurrences exist; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="substring" /> is null.</exception>
    public static bool HasMultipleInstancesOf(
        this string? value,
        string substring,
        StringComparison comparison = StringComparison.Ordinal
    ) =>
        value.CountOccurrences(substring, comparison) > 1;

    /// <summary>
    ///     Returns the index of the specified occurrence of a substring.
    /// </summary>
    /// <param name="value">The string to search.</param>
    /// <param name="substring">The substring to find.</param>
    /// <param name="occurrence">The one-based occurrence number.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>The zero-based index of the occurrence, or -1 when unavailable.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="substring" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="occurrence" /> is less than 1.</exception>
    public static int IndexOfOccurrence(
        this string? value,
        string substring,
        int occurrence,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(substring);
        ArgumentOutOfRangeException.ThrowIfLessThan(occurrence, 1);

        if (value is null || substring.Length == 0)
            return -1;

        int index = 0;
        int result = -1;
        for (int current = 0; current < occurrence; current++)
        {
            result = value.IndexOf(substring, index, comparison);
            if (result < 0)
                return -1;

            index = result + substring.Length;
        }

        return result;
    }

    /// <summary>
    ///     Replaces the first occurrence of a substring.
    /// </summary>
    /// <param name="value">The string to update.</param>
    /// <param name="oldValue">The substring to replace.</param>
    /// <param name="newValue">The replacement string.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>The updated string, or the original value when no match exists.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="oldValue" /> or <paramref name="newValue" /> is null.
    /// </exception>
    public static string? ReplaceFirst(
        this string? value,
        string oldValue,
        string newValue,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(oldValue);
        ArgumentNullException.ThrowIfNull(newValue);

        if (value is null || oldValue.Length == 0)
            return value;

        int index = value.IndexOf(oldValue, comparison);
        return index < 0
            ? value
            : value[..index] + newValue + value[(index + oldValue.Length)..];
    }

    /// <summary>
    ///     Replaces the last occurrence of a substring.
    /// </summary>
    /// <param name="value">The string to update.</param>
    /// <param name="oldValue">The substring to replace.</param>
    /// <param name="newValue">The replacement string.</param>
    /// <param name="comparison">The string comparison to use.</param>
    /// <returns>The updated string, or the original value when no match exists.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="oldValue" /> or <paramref name="newValue" /> is null.
    /// </exception>
    public static string? ReplaceLast(
        this string? value,
        string oldValue,
        string newValue,
        StringComparison comparison = StringComparison.Ordinal
    )
    {
        ArgumentNullException.ThrowIfNull(oldValue);
        ArgumentNullException.ThrowIfNull(newValue);

        if (value is null || oldValue.Length == 0)
            return value;

        int index = value.LastIndexOf(oldValue, comparison);
        return index < 0
            ? value
            : value[..index] + newValue + value[(index + oldValue.Length)..];
    }

    /// <summary>
    ///     Removes all digit characters from the string.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The string without digits, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? RemoveDigits(this string? value)
    {
        if (value is null)
            return null;

        StringBuilder builder = new(value.Length);
        foreach (char character in value)
        {
            if (!char.IsDigit(character))
                builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Removes all letter characters from the string.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The string without letters, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? RemoveLetters(this string? value)
    {
        if (value is null)
            return null;

        StringBuilder builder = new(value.Length);
        foreach (char character in value)
        {
            if (!char.IsLetter(character))
                builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Removes characters that are not letters, digits, or white-space.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The cleaned string, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? RemoveSpecialCharacters(this string? value)
    {
        if (value is null)
            return null;

        StringBuilder builder = new(value.Length);
        foreach (char character in value)
        {
            if (char.IsLetterOrDigit(character) || char.IsWhiteSpace(character))
                builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Returns a string containing only digit characters from the input.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The digits, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? OnlyDigits(this string? value)
    {
        if (value is null)
            return null;

        StringBuilder builder = new(value.Length);
        foreach (char character in value)
        {
            if (char.IsDigit(character))
                builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Returns a string containing only letter characters from the input.
    /// </summary>
    /// <param name="value">The string to process.</param>
    /// <returns>The letters, or <c>null</c> when <paramref name="value" /> is null.</returns>
    public static string? OnlyLetters(this string? value)
    {
        if (value is null)
            return null;

        StringBuilder builder = new(value.Length);
        foreach (char character in value)
        {
            if (char.IsLetter(character))
                builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Determines whether all characters are ASCII.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string contains only ASCII characters; otherwise, <c>false</c>.</returns>
    public static bool IsAscii(this string? value)
    {
        if (value is null)
            return false;

        foreach (char character in value)
        {
            if (character > 127)
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Determines whether the string contains letters and all letters are uppercase.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string is uppercase; otherwise, <c>false</c>.</returns>
    public static bool IsUpper(this string? value)
    {
        if (value is null)
            return false;

        bool hasLetter = false;
        foreach (char character in value)
        {
            if (!char.IsLetter(character))
                continue;

            hasLetter = true;
            if (!char.IsUpper(character))
                return false;
        }

        return hasLetter;
    }

    /// <summary>
    ///     Determines whether the string contains letters and all letters are lowercase.
    /// </summary>
    /// <param name="value">The string to inspect.</param>
    /// <returns><c>true</c> when the string is lowercase; otherwise, <c>false</c>.</returns>
    public static bool IsLower(this string? value)
    {
        if (value is null)
            return false;

        bool hasLetter = false;
        foreach (char character in value)
        {
            if (!char.IsLetter(character))
                continue;

            hasLetter = true;
            if (!char.IsLower(character))
                return false;
        }

        return hasLetter;
    }

    /// <summary>
    ///     Converts the string to a date and time with offset or returns a fallback value.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <returns>The parsed value or <paramref name="defaultValue" />.</returns>
    public static DateTimeOffset ToDateTimeOffset(
        this string? value,
        DateTimeOffset defaultValue = default
    ) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces,
            out DateTimeOffset result)
            ? result
            : defaultValue;

    /// <summary>
    ///     Converts the string to a time span or returns a fallback value.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <returns>The parsed time span or <paramref name="defaultValue" />.</returns>
    public static TimeSpan ToTimeSpan(this string? value, TimeSpan defaultValue = default) =>
        TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out TimeSpan result) ? result : defaultValue;

    /// <summary>
    ///     Converts the string to the enumeration type or returns a fallback value.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <param name="ignoreCase">Whether parsing ignores case.</param>
    /// <returns>The parsed enumeration value or <paramref name="defaultValue" />.</returns>
    public static TEnum ToEnum<TEnum>(
        this string? value,
        TEnum defaultValue,
        bool ignoreCase = true
    ) where TEnum : struct, Enum =>
        value is not null && Enum.TryParse(value, ignoreCase, out TEnum result) ? result : defaultValue;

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