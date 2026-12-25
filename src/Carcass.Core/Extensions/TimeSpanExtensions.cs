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
///     Provides extension methods for time spans.
/// </summary>
public static class TimeSpanExtensions
{
    /// <summary>
    ///     Determines whether the time span is greater than zero.
    /// </summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the time span is positive; otherwise, <c>false</c>.</returns>
    public static bool IsPositive(this TimeSpan value) =>
        value > TimeSpan.Zero;

    /// <summary>
    ///     Determines whether the time span is less than zero.
    /// </summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the time span is negative; otherwise, <c>false</c>.</returns>
    public static bool IsNegative(this TimeSpan value) =>
        value < TimeSpan.Zero;

    /// <summary>
    ///     Determines whether the time span is zero.
    /// </summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the time span equals zero; otherwise, <c>false</c>.</returns>
    public static bool IsZero(this TimeSpan value) =>
        value == TimeSpan.Zero;

    /// <summary>
    ///     Formats the time span using compact day, hour, minute, and second units.
    /// </summary>
    /// <param name="value">The time span to format.</param>
    /// <returns>The human-readable time span.</returns>
    public static string ToHumanString(this TimeSpan value)
    {
        if (value == TimeSpan.Zero)
            return "0s";

        TimeSpan absolute = value.Duration();
        StringBuilder builder = new();
        if (value < TimeSpan.Zero)
            builder.Append('-');

        if (absolute.Days > 0)
            builder.Append(absolute.Days).Append('d').Append(' ');

        if (absolute.Hours > 0)
            builder.Append(absolute.Hours).Append('h').Append(' ');

        if (absolute.Minutes > 0)
            builder.Append(absolute.Minutes).Append('m').Append(' ');

        if (absolute.Seconds > 0 || absolute.TotalSeconds < 1)
        {
            if (absolute.TotalSeconds < 1)
                builder.Append(absolute.Milliseconds).Append("ms");
            else
                builder.Append(absolute.Seconds).Append('s');
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>
    ///     Rounds the time span to the nearest interval.
    /// </summary>
    /// <param name="value">The time span to round.</param>
    /// <param name="interval">The rounding interval.</param>
    /// <returns>The rounded time span.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="interval" /> is not positive.</exception>
    public static TimeSpan RoundTo(this TimeSpan value, TimeSpan interval)
    {
        if (interval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(interval), interval, "The interval must be positive.");

        decimal units = Math.Round((decimal) value.Ticks / interval.Ticks, MidpointRounding.AwayFromZero);
        return TimeSpan.FromTicks(checked((long) (units * interval.Ticks)));
    }

    /// <summary>
    ///     Rounds the time span down to the nearest interval.
    /// </summary>
    /// <param name="value">The time span to round.</param>
    /// <param name="interval">The rounding interval.</param>
    /// <returns>The rounded time span.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="interval" /> is not positive.</exception>
    public static TimeSpan FloorTo(this TimeSpan value, TimeSpan interval)
    {
        if (interval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(interval), interval, "The interval must be positive.");

        decimal units = Math.Floor((decimal) value.Ticks / interval.Ticks);
        return TimeSpan.FromTicks(checked((long) (units * interval.Ticks)));
    }

    /// <summary>
    ///     Rounds the time span up to the nearest interval.
    /// </summary>
    /// <param name="value">The time span to round.</param>
    /// <param name="interval">The rounding interval.</param>
    /// <returns>The rounded time span.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="interval" /> is not positive.</exception>
    public static TimeSpan CeilingTo(this TimeSpan value, TimeSpan interval)
    {
        if (interval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(interval), interval, "The interval must be positive.");

        decimal units = Math.Ceiling((decimal) value.Ticks / interval.Ticks);
        return TimeSpan.FromTicks(checked((long) (units * interval.Ticks)));
    }

    /// <summary>
    ///     Multiplies the time span by a factor.
    /// </summary>
    /// <param name="value">The time span to multiply.</param>
    /// <param name="factor">The multiplication factor.</param>
    /// <returns>The multiplied time span.</returns>
    public static TimeSpan Multiply(this TimeSpan value, double factor) =>
        TimeSpan.FromTicks((long) Math.Round(value.Ticks * factor));

    /// <summary>
    ///     Sums time spans in the sequence.
    /// </summary>
    /// <param name="source">The time spans to sum.</param>
    /// <returns>The sum of time spans.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static TimeSpan Sum(this IEnumerable<TimeSpan> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        TimeSpan sum = TimeSpan.Zero;
        foreach (TimeSpan value in source)
            sum = sum.Add(value);

        return sum;
    }

    /// <summary>
    ///     Computes the average of time spans in the sequence.
    /// </summary>
    /// <param name="source">The time spans to average.</param>
    /// <returns>The average time span.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the sequence is empty.</exception>
    public static TimeSpan Average(this IEnumerable<TimeSpan> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        long totalTicks = 0;
        int count = 0;
        foreach (TimeSpan value in source)
        {
            totalTicks = checked(totalTicks + value.Ticks);
            count++;
        }

        if (count == 0)
            throw new InvalidOperationException("The sequence contains no elements.");

        return TimeSpan.FromTicks(totalTicks / count);
    }
}