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

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for 64-bit integers.
/// </summary>
public static class Int64Extensions
{
    private static readonly string[] FileSizeUnits = ["B", "KB", "MB", "GB", "TB", "PB"];

    /// <summary>
    ///     Formats a byte count using binary size units.
    /// </summary>
    /// <param name="bytes">The number of bytes.</param>
    /// <param name="formatProvider">An optional format provider.</param>
    /// <returns>The formatted file size.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="bytes" /> is negative.</exception>
    public static string ToFileSize(this long bytes, IFormatProvider? formatProvider = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bytes);

        IFormatProvider provider = formatProvider ?? CultureInfo.InvariantCulture;
        double size = bytes;
        int unitIndex = 0;
        while (size >= 1024d && unitIndex < FileSizeUnits.Length - 1)
        {
            size /= 1024d;
            unitIndex++;
        }

        return $"{size.ToString("0.##", provider)} {FileSizeUnits[unitIndex]}";
    }

    /// <summary>
    ///     Formats the integer with an ordinal suffix.
    /// </summary>
    /// <param name="value">The integer to format.</param>
    /// <returns>The integer followed by its ordinal suffix.</returns>
    public static string ToOrdinal(this long value)
    {
        long absolute = Math.Abs(value);
        long lastTwoDigits = absolute % 100;
        string suffix = lastTwoDigits is 11 or 12 or 13
            ? "th"
            : (absolute % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th"
            };

        return value.ToString(CultureInfo.InvariantCulture) + suffix;
    }

    /// <summary>
    ///     Converts the integer to a deterministic GUID.
    /// </summary>
    /// <param name="value">The integer to convert.</param>
    /// <returns>A deterministic GUID based on the integer.</returns>
    public static Guid ToGuid(this long value) =>
        value >= int.MinValue && value <= int.MaxValue
            ? new Guid((int) value, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)
            : new Guid((int) (value >> 32), (short) (value >> 16), (short) value, 0, 0, 0, 0, 0, 0, 0, 0);

    /// <summary>
    ///     Determines whether the integer is a prime number.
    /// </summary>
    /// <param name="value">The integer to inspect.</param>
    /// <returns><c>true</c> when the integer is prime; otherwise, <c>false</c>.</returns>
    public static bool IsPrime(this long value)
    {
        if (value < 2)
            return false;

        if (value == 2)
            return true;

        if (value % 2 == 0)
            return false;

        long limit = (long) Math.Sqrt(value);
        for (long divisor = 3; divisor <= limit; divisor += 2)
        {
            if (value % divisor == 0)
                return false;
        }

        return true;
    }
}