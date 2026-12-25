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
    ///     Returns the first instant of the week while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <param name="firstDayOfWeek">The first day of the week. Defaults to Monday.</param>
    /// <returns>The first day of the week with the time set to midnight.</returns>
    public static DateTimeOffset StartOfWeek(
        this DateTimeOffset value,
        DayOfWeek firstDayOfWeek = DayOfWeek.Monday
    )
    {
        int offset = ((int) value.DayOfWeek - (int) firstDayOfWeek + 7) % 7;
        return StartOfDay(value).AddDays(-offset);
    }

    /// <summary>
    ///     Returns the last instant of the week while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <param name="firstDayOfWeek">The first day of the week. Defaults to Monday.</param>
    /// <returns>The last day of the week with the time set to the last tick of the day.</returns>
    public static DateTimeOffset EndOfWeek(
        this DateTimeOffset value,
        DayOfWeek firstDayOfWeek = DayOfWeek.Monday
    ) =>
        StartOfWeek(value, firstDayOfWeek).AddDays(7).AddTicks(-1);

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
    /// <returns>The last day of the month with the time set to the last tick of the day and the same offset.</returns>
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
    ///     Returns the first instant of the year while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The first day of the year with the time set to midnight.</returns>
    public static DateTimeOffset StartOfYear(this DateTimeOffset value) =>
        new(value.Year, 1, 1, 0, 0, 0, value.Offset);

    /// <summary>
    ///     Returns the last instant of the year while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The last day of the year with the time set to the last tick of the day.</returns>
    public static DateTimeOffset EndOfYear(this DateTimeOffset value) =>
        new DateTimeOffset(value.Year, 12, 31, 23, 59, 59, value.Offset)
            .AddTicks(TimeSpan.TicksPerSecond - 1);

    /// <summary>
    ///     Determines whether the date falls on a Saturday or Sunday.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the date is a weekend day; otherwise, <c>false</c>.</returns>
    public static bool IsWeekend(this DateTimeOffset value) =>
        value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>
    ///     Determines whether the date falls on a weekday.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the date is Monday through Friday; otherwise, <c>false</c>.</returns>
    public static bool IsWeekday(this DateTimeOffset value) =>
        !value.IsWeekend();

    /// <summary>
    ///     Converts the date and time to a date-only value.
    /// </summary>
    /// <param name="value">The date and time to convert.</param>
    /// <returns>The date portion in the represented offset.</returns>
    public static DateOnly ToDateOnly(this DateTimeOffset value) =>
        DateOnly.FromDateTime(value.DateTime);

    /// <summary>
    ///     Converts the date and time to a time-only value.
    /// </summary>
    /// <param name="value">The date and time to convert.</param>
    /// <returns>The time portion in the represented offset.</returns>
    public static TimeOnly ToTimeOnly(this DateTimeOffset value) =>
        TimeOnly.FromDateTime(value.DateTime);

    /// <summary>
    ///     Determines whether two values fall on the same day.
    /// </summary>
    /// <param name="value">The first value.</param>
    /// <param name="other">The second value.</param>
    /// <returns><c>true</c> when both values have the same calendar date; otherwise, <c>false</c>.</returns>
    public static bool IsSameDay(this DateTimeOffset value, DateTimeOffset other) =>
        value.Date == other.Date;

    /// <summary>
    ///     Determines whether two values fall in the same month and year.
    /// </summary>
    /// <param name="value">The first value.</param>
    /// <param name="other">The second value.</param>
    /// <returns><c>true</c> when both values have the same month and year; otherwise, <c>false</c>.</returns>
    public static bool IsSameMonth(this DateTimeOffset value, DateTimeOffset other) =>
        value.Year == other.Year && value.Month == other.Month;

    /// <summary>
    ///     Determines whether two values fall in the same year.
    /// </summary>
    /// <param name="value">The first value.</param>
    /// <param name="other">The second value.</param>
    /// <returns><c>true</c> when both values have the same year; otherwise, <c>false</c>.</returns>
    public static bool IsSameYear(this DateTimeOffset value, DateTimeOffset other) =>
        value.Year == other.Year;

    /// <summary>
    ///     Returns the first instant of the hour while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The date and time with minutes, seconds, and fractional seconds set to zero.</returns>
    public static DateTimeOffset StartOfHour(this DateTimeOffset value) =>
        new(value.Year, value.Month, value.Day, value.Hour, 0, 0, value.Offset);

    /// <summary>
    ///     Returns the last instant of the hour while preserving the offset.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The date and time at the last tick of the hour.</returns>
    public static DateTimeOffset EndOfHour(this DateTimeOffset value) =>
        StartOfHour(value).AddHours(1).AddTicks(-1);
}