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
///     Provides extension methods for <see cref="StringBuilder" />.
/// </summary>
public static class StringBuilderExtensions
{
    /// <summary>
    ///     Appends a value when the condition is true.
    /// </summary>
    /// <param name="builder">The builder to update.</param>
    /// <param name="condition">The condition that enables appending.</param>
    /// <param name="value">The value to append.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder" /> is null.</exception>
    public static StringBuilder AppendIf(this StringBuilder builder, bool condition, string? value)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return condition ? builder.Append(value) : builder;
    }

    /// <summary>
    ///     Appends a value and a line terminator when the condition is true.
    /// </summary>
    /// <param name="builder">The builder to update.</param>
    /// <param name="condition">The condition that enables appending.</param>
    /// <param name="value">The value to append.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder" /> is null.</exception>
    public static StringBuilder AppendLineIf(this StringBuilder builder, bool condition, string? value)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return condition ? builder.AppendLine(value) : builder;
    }

    /// <summary>
    ///     Appends a value when it is not null.
    /// </summary>
    /// <param name="builder">The builder to update.</param>
    /// <param name="value">The value to append.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder" /> is null.</exception>
    public static StringBuilder AppendIfNotNull(this StringBuilder builder, string? value)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return value is null ? builder : builder.Append(value);
    }

    /// <summary>
    ///     Appends a value and a line terminator when it is not null.
    /// </summary>
    /// <param name="builder">The builder to update.</param>
    /// <param name="value">The value to append.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder" /> is null.</exception>
    public static StringBuilder AppendLineIfNotNull(this StringBuilder builder, string? value)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return value is null ? builder : builder.AppendLine(value);
    }

    /// <summary>
    ///     Appends all values separated by the specified separator.
    /// </summary>
    /// <param name="builder">The builder to update.</param>
    /// <param name="separator">The separator placed between values.</param>
    /// <param name="values">The values to append.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="builder" />, <paramref name="separator" />, or <paramref name="values" /> is null.
    /// </exception>
    public static StringBuilder AppendJoin(
        this StringBuilder builder,
        string separator,
        IEnumerable<string?> values
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(separator);
        ArgumentNullException.ThrowIfNull(values);

        return builder.Append(string.Join(separator, values));
    }

    /// <summary>
    ///     Removes trailing occurrences of the specified character.
    /// </summary>
    /// <param name="builder">The builder to update.</param>
    /// <param name="trimCharacter">The character to remove from the end.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder" /> is null.</exception>
    public static StringBuilder TrimEnd(this StringBuilder builder, char trimCharacter)
    {
        ArgumentNullException.ThrowIfNull(builder);

        int length = builder.Length;
        while (length > 0 && builder[length - 1] == trimCharacter)
            length--;

        builder.Length = length;
        return builder;
    }

    /// <summary>
    ///     Removes leading occurrences of the specified character.
    /// </summary>
    /// <param name="builder">The builder to update.</param>
    /// <param name="trimCharacter">The character to remove from the start.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder" /> is null.</exception>
    public static StringBuilder TrimStart(this StringBuilder builder, char trimCharacter)
    {
        ArgumentNullException.ThrowIfNull(builder);

        int startIndex = 0;
        while (startIndex < builder.Length && builder[startIndex] == trimCharacter)
            startIndex++;

        if (startIndex > 0)
            builder.Remove(0, startIndex);

        return builder;
    }
}