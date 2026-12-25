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

using System.ComponentModel;
using System.Reflection;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for working with enumerations.
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    ///     Retrieves the description attribute value associated with the specified enumeration value.
    /// </summary>
    /// <param name="value">The enumeration value for which to retrieve the description.</param>
    /// <returns>
    ///     The description associated with the specified enumeration value, or <c>null</c> if no description attribute is
    ///     found.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="value" /> is null.</exception>
    public static string? GetDescription(this Enum value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value
            .GetType()
            .GetMember(value.ToString())
            .FirstOrDefault()
            ?.GetCustomAttribute<DescriptionAttribute>()
            ?.Description;
    }

    /// <summary>
    ///     Determines whether the enumeration value has a description attribute.
    /// </summary>
    /// <param name="value">The enumeration value to inspect.</param>
    /// <returns><c>true</c> when a description attribute exists; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value" /> is null.</exception>
    public static bool HasDescription(this Enum value) =>
        value.GetDescription() is not null;

    /// <summary>
    ///     Returns a display name using the description attribute or a word-split member name.
    /// </summary>
    /// <param name="value">The enumeration value to format.</param>
    /// <returns>The display name.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value" /> is null.</exception>
    public static string GetDisplayName(this Enum value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value.GetDescription() ?? value.ToString().ToDisplayName() ?? string.Empty;
    }

    /// <summary>
    ///     Parses a string into the enumeration type or returns a fallback value.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="value">The string to parse.</param>
    /// <param name="defaultValue">The value returned when parsing fails.</param>
    /// <param name="ignoreCase">Whether parsing ignores case.</param>
    /// <returns>The parsed enumeration value or <paramref name="defaultValue" />.</returns>
    public static TEnum ParseEnum<TEnum>(
        this string? value,
        TEnum defaultValue,
        bool ignoreCase = true
    ) where TEnum : struct, Enum =>
        value is not null && Enum.TryParse(value, ignoreCase, out TEnum result) ? result : defaultValue;

    /// <summary>
    ///     Attempts to parse a string into the enumeration type.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="value">The string to parse.</param>
    /// <param name="result">The parsed enumeration value when successful.</param>
    /// <param name="ignoreCase">Whether parsing ignores case.</param>
    /// <returns><c>true</c> when parsing succeeds; otherwise, <c>false</c>.</returns>
    public static bool TryParseEnum<TEnum>(
        this string? value,
        out TEnum result,
        bool ignoreCase = true
    ) where TEnum : struct, Enum
    {
        if (value is null)
        {
            result = default;
            return false;
        }

        return Enum.TryParse(value, ignoreCase, out result);
    }

    /// <summary>
    ///     Determines whether the value is defined in the enumeration.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="value">The enumeration value to inspect.</param>
    /// <returns><c>true</c> when the value is defined; otherwise, <c>false</c>.</returns>
    public static bool IsDefined<TEnum>(this TEnum value) where TEnum : struct, Enum =>
        Enum.IsDefined(value);

    /// <summary>
    ///     Returns the defined flags set in a flags enumeration value.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="value">The flags value to inspect.</param>
    /// <returns>The defined flags present in the value.</returns>
    public static IReadOnlyList<TEnum> GetFlags<TEnum>(this TEnum value) where TEnum : struct, Enum
    {
        List<TEnum> result = [];
        foreach (TEnum flag in Enum.GetValues<TEnum>())
        {
            if (value.HasFlag(flag) && !Equals(flag, default(TEnum)))
                result.Add(flag);
        }

        return result.AsReadOnly();
    }
}