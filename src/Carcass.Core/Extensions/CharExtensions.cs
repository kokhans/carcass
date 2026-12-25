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
///     Provides extension methods for character inspection, classification, and conversion.
/// </summary>
public static class CharExtensions
{
    /// <summary>
    ///     Converts a given character to its ASCII equivalent if it has a diacritic or regional variation,
    ///     otherwise returns the character as a string.
    /// </summary>
    /// <param name="c">The character to convert to its ASCII equivalent.</param>
    /// <returns>A string representation of the ASCII equivalent of the character.</returns>
    public static string ToAscii(this char c)
    {
        string s = c.ToString().ToLowerInvariant();

        if ("àåáâäãåą".Contains(s, StringComparison.Ordinal))
            return "a";

        if ("èéêëę".Contains(s, StringComparison.Ordinal))
            return "e";

        if ("ìíîïı".Contains(s, StringComparison.Ordinal))
            return "i";

        if ("òóôõöøőð".Contains(s, StringComparison.Ordinal))
            return "o";

        if ("ùúûüŭů".Contains(s, StringComparison.Ordinal))
            return "u";

        if ("çćčĉ".Contains(s, StringComparison.Ordinal))
            return "c";

        if ("żźž".Contains(s, StringComparison.Ordinal))
            return "z";

        if ("śşšŝ".Contains(s, StringComparison.Ordinal))
            return "s";

        if ("ñń".Contains(s, StringComparison.Ordinal))
            return "n";

        if ("ýÿ".Contains(s, StringComparison.Ordinal))
            return "y";

        if ("ğĝ".Contains(s, StringComparison.Ordinal))
            return "g";

        return c switch
        {
            'ř' => "r",
            'ł' => "l",
            'đ' => "d",
            'ß' => "ss",
            'Þ' => "th",
            'ĥ' => "h",
            'ĵ' => "j",
            _ => c.ToString()
        };
    }

    /// <summary>
    ///     Determines whether the character is an ASCII letter.
    /// </summary>
    /// <param name="value">The character to inspect.</param>
    /// <returns><c>true</c> when the character is A through Z or a through z; otherwise, <c>false</c>.</returns>
    public static bool IsAsciiLetter(this char value) =>
        value is >= 'A' and <= 'Z' or >= 'a' and <= 'z';

    /// <summary>
    ///     Determines whether the character is an ASCII digit.
    /// </summary>
    /// <param name="value">The character to inspect.</param>
    /// <returns><c>true</c> when the character is 0 through 9; otherwise, <c>false</c>.</returns>
    public static bool IsAsciiDigit(this char value) =>
        value is >= '0' and <= '9';

    /// <summary>
    ///     Determines whether the character is an ASCII letter or digit.
    /// </summary>
    /// <param name="value">The character to inspect.</param>
    /// <returns><c>true</c> when the character is alphanumeric ASCII; otherwise, <c>false</c>.</returns>
    public static bool IsAsciiLetterOrDigit(this char value) =>
        value.IsAsciiLetter() || value.IsAsciiDigit();

    /// <summary>
    ///     Determines whether the character is an ASCII hexadecimal digit.
    /// </summary>
    /// <param name="value">The character to inspect.</param>
    /// <returns><c>true</c> when the character is a hexadecimal digit; otherwise, <c>false</c>.</returns>
    public static bool IsHexDigit(this char value) =>
        value.IsAsciiDigit() ||
        value is >= 'A' and <= 'F' or >= 'a' and <= 'f';

    /// <summary>
    ///     Determines whether the character is a vowel.
    /// </summary>
    /// <param name="value">The character to inspect.</param>
    /// <returns><c>true</c> when the character is an ASCII vowel; otherwise, <c>false</c>.</returns>
    public static bool IsVowel(this char value) =>
        char.ToLowerInvariant(value) is 'a' or 'e' or 'i' or 'o' or 'u';

    /// <summary>
    ///     Determines whether the character is a consonant.
    /// </summary>
    /// <param name="value">The character to inspect.</param>
    /// <returns><c>true</c> when the character is an ASCII consonant; otherwise, <c>false</c>.</returns>
    public static bool IsConsonant(this char value) =>
        value.IsAsciiLetter() && !value.IsVowel();

    /// <summary>
    ///     Repeats the character the specified number of times.
    /// </summary>
    /// <param name="value">The character to repeat.</param>
    /// <param name="count">The number of repetitions.</param>
    /// <returns>A string containing the repeated character.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static string Repeat(this char value, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        return new string(value, count);
    }
}