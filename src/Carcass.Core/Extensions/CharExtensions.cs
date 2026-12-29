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
        char normalized = char.ToLowerInvariant(c);
        string s = normalized.ToString();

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

        return normalized switch
        {
            'ř' => "r",
            'ł' => "l",
            'đ' => "d",
            'ß' => "ss",
            'þ' => "th",
            'ĥ' => "h",
            'ĵ' => "j",
            _ => c.ToString()
        };
    }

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
        char.IsAsciiLetter(value) && !value.IsVowel();

}