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
///     Provides extension methods for date and time boundaries with offsets.
/// </summary>
public static class DateTimeOffsetExtensions
{
    /// <summary>
    ///     Returns the first instant of the day while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The date with the time set to midnight and the same offset.</returns>
    public static DateTimeOffset StartOfDay(this DateTimeOffset value) =>
        new(value.Year, value.Month, value.Day, 0, 0, 0, value.Offset);

    /// <summary>
    ///     Returns the last instant of the day while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The date with the time set to the last tick of the day and the same offset.</returns>
    public static DateTimeOffset EndOfDay(this DateTimeOffset value) =>
        new DateTimeOffset(value.Year, value.Month, value.Day, 23, 59, 59, value.Offset)
            .AddTicks(TimeSpan.TicksPerSecond - 1);

    /// <summary>
    ///     Returns the first instant of the month while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The first day of the month with the time set to midnight and the same offset.</returns>
    public static DateTimeOffset StartOfMonth(this DateTimeOffset value) =>
        new(value.Year, value.Month, 1, 0, 0, 0, value.Offset);

    /// <summary>
    ///     Returns the last instant of the month while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>
    ///     The last day of the month with the time set to the last tick of the day and the same offset.
    /// </returns>
    public static DateTimeOffset EndOfMonth(this DateTimeOffset value) =>
        new DateTimeOffset(
            value.Year,
            value.Month,
            DateTime.DaysInMonth(value.Year, value.Month),
            23,
            59,
            59,
            value.Offset
        ).AddTicks(TimeSpan.TicksPerSecond - 1);

    /// <summary>
    ///     Determines whether the date falls on a Saturday or Sunday.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the date is a weekend day; otherwise, <c>false</c>.</returns>
    public static bool IsWeekend(this DateTimeOffset value) =>
        value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
}