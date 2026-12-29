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
///     Provides extension methods for 32-bit integers.
/// </summary>
public static class Int32Extensions
{
    /// <summary>
    ///     Determines whether the integer is a prime number.
    /// </summary>
    /// <param name="value">The integer to inspect.</param>
    /// <returns><c>true</c> when the integer is prime; otherwise, <c>false</c>.</returns>
    public static bool IsPrime(this int value)
    {
        if (value < 2)
            return false;

        if (value == 2)
            return true;

        if (value % 2 == 0)
            return false;

        int limit = (int) Math.Sqrt(value);
        for (int divisor = 3; divisor <= limit; divisor += 2)
        {
            if (value % divisor == 0)
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Formats the integer with an ordinal suffix.
    /// </summary>
    /// <param name="value">The integer to format.</param>
    /// <returns>The integer followed by its ordinal suffix.</returns>
    public static string ToOrdinal(this int value)
    {
        int lastTwoDigits = Math.Abs(value % 100);
        string suffix = lastTwoDigits is 11 or 12 or 13
            ? "th"
            : Math.Abs(value % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th"
            };

        return value.ToString(CultureInfo.InvariantCulture) + suffix;
    }

    /// <summary>
    ///     Converts a one-based column number to an Excel column name.
    /// </summary>
    /// <param name="columnNumber">The one-based column number.</param>
    /// <returns>The Excel column name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="columnNumber" /> is less than 1.</exception>
    public static string ToExcelColumnName(this int columnNumber)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columnNumber, 1);

        string result = string.Empty;
        int current = columnNumber;
        while (current > 0)
        {
            current--;
            result = (char) ('A' + current % 26) + result;
            current /= 26;
        }

        return result;
    }

    /// <summary>
    ///     Executes an action the specified number of times.
    /// </summary>
    /// <param name="count">The number of iterations.</param>
    /// <param name="action">The action to execute.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static void Times(this int count, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        for (int i = 0; i < count; i++)
            action();
    }

    /// <summary>
    ///     Executes an indexed action the specified number of times.
    /// </summary>
    /// <param name="count">The number of iterations.</param>
    /// <param name="action">The action receiving the zero-based index.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="count" /> is negative.</exception>
    public static void Times(this int count, Action<int> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        for (int i = 0; i < count; i++)
            action(i);
    }

    /// <summary>
    ///     Creates an inclusive integer range from the start to the end in either direction.
    /// </summary>
    /// <param name="start">The range start.</param>
    /// <param name="end">The range end.</param>
    /// <returns>The inclusive integer range.</returns>
    public static IReadOnlyList<int> RangeTo(this int start, int end)
    {
        if (start == end)
            return [start];

        int step = start < end ? 1 : -1;
        long count = Math.Abs((long) end - start) + 1;
        if (count > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(end), "The inclusive range is too large.");

        List<int> values = new((int) count);
        long current = start;
        for (long i = 0; i < count; i++)
        {
            values.Add((int) current);
            current += step;
        }

        return values.AsReadOnly();
    }

    /// <summary>
    ///     Converts the integer to a deterministic GUID.
    /// </summary>
    /// <param name="value">The integer to convert.</param>
    /// <returns>A deterministic GUID based on the integer.</returns>
    public static Guid ToGuid(this int value) =>
        new(value, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    /// <summary>
    ///     Determines whether the integer is divisible by the specified divisor.
    /// </summary>
    /// <param name="value">The integer to inspect.</param>
    /// <param name="divisor">The divisor.</param>
    /// <returns><c>true</c> when the remainder is zero; otherwise, <c>false</c>.</returns>
    /// <exception cref="DivideByZeroException">Thrown when <paramref name="divisor" /> is zero.</exception>
    public static bool IsDivisibleBy(this int value, int divisor) =>
        value % divisor == 0;

    /// <summary>
    ///     Computes the greatest common divisor of two integers.
    /// </summary>
    /// <param name="first">The first integer.</param>
    /// <param name="second">The second integer.</param>
    /// <returns>The greatest common divisor.</returns>
    public static int GreatestCommonDivisor(this int first, int second)
    {
        long left = Math.Abs((long) first);
        long right = Math.Abs((long) second);
        while (right != 0)
        {
            long remainder = left % right;
            left = right;
            right = remainder;
        }

        return (int) left;
    }

    /// <summary>
    ///     Computes the least common multiple of two integers.
    /// </summary>
    /// <param name="first">The first integer.</param>
    /// <param name="second">The second integer.</param>
    /// <returns>The least common multiple.</returns>
    /// <exception cref="OverflowException">Thrown when the result exceeds the range of an integer.</exception>
    public static int LeastCommonMultiple(this int first, int second)
    {
        if (first == 0 || second == 0)
            return 0;

        int gcd = first.GreatestCommonDivisor(second);
        return checked(Math.Abs(first / gcd) * Math.Abs(second));
    }
}