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
///     Provides extension methods for time-only values.
/// </summary>
public static class TimeOnlyExtensions
{
    /// <summary>
    ///     Determines whether the time falls between the bounds, including bounds and overnight ranges.
    /// </summary>
    /// <param name="value">The time to test.</param>
    /// <param name="start">The inclusive range start.</param>
    /// <param name="end">The inclusive range end.</param>
    /// <returns><c>true</c> when the time is within the range; otherwise, <c>false</c>.</returns>
    public static bool IsBetween(this TimeOnly value, TimeOnly start, TimeOnly end) =>
        start <= end
            ? value >= start && value <= end
            : value >= start || value <= end;

    /// <summary>
    ///     Determines whether the time is before noon.
    /// </summary>
    /// <param name="value">The time to inspect.</param>
    /// <returns><c>true</c> when the hour is before 12; otherwise, <c>false</c>.</returns>
    public static bool IsMorning(this TimeOnly value) =>
        value.Hour < 12;

    /// <summary>
    ///     Determines whether the time is from noon through 17:59.
    /// </summary>
    /// <param name="value">The time to inspect.</param>
    /// <returns><c>true</c> when the hour is from 12 through 17; otherwise, <c>false</c>.</returns>
    public static bool IsAfternoon(this TimeOnly value) =>
        value.Hour is >= 12 and < 18;

    /// <summary>
    ///     Determines whether the time is from 18:00 onward.
    /// </summary>
    /// <param name="value">The time to inspect.</param>
    /// <returns><c>true</c> when the hour is 18 or later; otherwise, <c>false</c>.</returns>
    public static bool IsEvening(this TimeOnly value) =>
        value.Hour >= 18;

    /// <summary>
    ///     Rounds the time to the nearest minute interval.
    /// </summary>
    /// <param name="value">The time to round.</param>
    /// <param name="intervalMinutes">The interval in minutes.</param>
    /// <returns>The rounded time.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="intervalMinutes" /> is less than 1 or greater than 1440.
    /// </exception>
    public static TimeOnly RoundToMinutes(this TimeOnly value, int intervalMinutes)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(intervalMinutes, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(intervalMinutes, 1440);

        int totalMinutes = value.Hour * 60 + value.Minute;
        int rounded = (int) Math.Round((double) totalMinutes / intervalMinutes, MidpointRounding.AwayFromZero) *
                      intervalMinutes;
        rounded %= 1440;
        return new TimeOnly(rounded / 60, rounded % 60);
    }

    /// <summary>
    ///     Converts the date and time to a time-only value.
    /// </summary>
    /// <param name="value">The date and time to convert.</param>
    /// <returns>The time portion.</returns>
    public static TimeOnly ToTimeOnly(this DateTime value) =>
        TimeOnly.FromDateTime(value);
}