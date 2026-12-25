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
///     Provides extension methods for date and time calculations.
/// </summary>
public static class DateTimeExtensions
{
    /// <summary>
    ///     Returns the first instant of the day.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The date with the time set to midnight.</returns>
    public static DateTime StartOfDay(this DateTime value) =>
        new(value.Year, value.Month, value.Day, 0, 0, 0, value.Kind);

    /// <summary>
    ///     Returns the last instant of the day.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The date with the time set to the last tick of the day.</returns>
    public static DateTime EndOfDay(this DateTime value) =>
        new DateTime(value.Year, value.Month, value.Day, 23, 59, 59, value.Kind)
            .AddTicks(TimeSpan.TicksPerSecond - 1);

    /// <summary>
    ///     Returns the first instant of the week.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <param name="firstDayOfWeek">The first day of the week. Defaults to Monday.</param>
    /// <returns>The first day of the week with the time set to midnight.</returns>
    public static DateTime StartOfWeek(this DateTime value, DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
    {
        int offset = ((int) value.DayOfWeek - (int) firstDayOfWeek + 7) % 7;
        return StartOfDay(value).AddDays(-offset);
    }

    /// <summary>
    ///     Returns the last instant of the week.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <param name="firstDayOfWeek">The first day of the week. Defaults to Monday.</param>
    /// <returns>The last day of the week with the time set to the last tick of the day.</returns>
    public static DateTime EndOfWeek(this DateTime value, DayOfWeek firstDayOfWeek = DayOfWeek.Monday) =>
        StartOfWeek(value, firstDayOfWeek).AddDays(7).AddTicks(-1);

    /// <summary>
    ///     Returns the first instant of the month.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The first day of the month with the time set to midnight.</returns>
    public static DateTime StartOfMonth(this DateTime value) =>
        new(value.Year, value.Month, 1, 0, 0, 0, value.Kind);

    /// <summary>
    ///     Returns the last instant of the month.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The last day of the month with the time set to the last tick of the day.</returns>
    public static DateTime EndOfMonth(this DateTime value) =>
        new DateTime(
            value.Year,
            value.Month,
            DateTime.DaysInMonth(value.Year, value.Month),
            23,
            59,
            59,
            value.Kind
        ).AddTicks(TimeSpan.TicksPerSecond - 1);

    /// <summary>
    ///     Returns the first instant of the year.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The first day of the year with the time set to midnight.</returns>
    public static DateTime StartOfYear(this DateTime value) =>
        new(value.Year, 1, 1, 0, 0, 0, value.Kind);

    /// <summary>
    ///     Returns the last instant of the year.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The last day of the year with the time set to the last tick of the day.</returns>
    public static DateTime EndOfYear(this DateTime value) =>
        new DateTime(value.Year, 12, 31, 23, 59, 59, value.Kind)
            .AddTicks(TimeSpan.TicksPerSecond - 1);

    /// <summary>
    ///     Returns the first instant of the quarter containing the date.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The first day of the quarter with the time set to midnight.</returns>
    public static DateTime StartOfQuarter(this DateTime value)
    {
        int quarterMonth = ((value.Month - 1) / 3) * 3 + 1;
        return new DateTime(value.Year, quarterMonth, 1, 0, 0, 0, value.Kind);
    }

    /// <summary>
    ///     Returns the last instant of the quarter containing the date.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The last instant of the quarter.</returns>
    public static DateTime EndOfQuarter(this DateTime value) =>
        StartOfQuarter(value).AddMonths(3).AddTicks(-1);

    /// <summary>
    ///     Determines whether the date falls on a Saturday or Sunday.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the date is a weekend day; otherwise, <c>false</c>.</returns>
    public static bool IsWeekend(this DateTime value) =>
        value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>
    ///     Determines whether the date falls on a weekday.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the date is Monday through Friday; otherwise, <c>false</c>.</returns>
    public static bool IsWeekday(this DateTime value) =>
        !value.IsWeekend();

    /// <summary>
    ///     Determines whether the date belongs to a leap year.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the year is a leap year; otherwise, <c>false</c>.</returns>
    public static bool IsLeapYear(this DateTime value) =>
        DateTime.IsLeapYear(value.Year);

    /// <summary>
    ///     Determines whether the date is February 29.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the date is a leap day; otherwise, <c>false</c>.</returns>
    public static bool IsLeapDay(this DateTime value) =>
        value.Month == 2 && value.Day == 29;

    /// <summary>
    ///     Determines whether the date is the first day of its month.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the day equals one; otherwise, <c>false</c>.</returns>
    public static bool IsFirstDayOfMonth(this DateTime value) =>
        value.Day == 1;

    /// <summary>
    ///     Determines whether the date is the last day of its month.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns><c>true</c> when the date is the last day of the month; otherwise, <c>false</c>.</returns>
    public static bool IsLastDayOfMonth(this DateTime value) =>
        value.Day == DateTime.DaysInMonth(value.Year, value.Month);

    /// <summary>
    ///     Returns the number of days in the month containing the date.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The number of days in the month.</returns>
    public static int DaysInMonth(this DateTime value) =>
        DateTime.DaysInMonth(value.Year, value.Month);

    /// <summary>
    ///     Calculates an age in complete years on the specified reference date.
    /// </summary>
    /// <param name="birthDate">The birth date.</param>
    /// <param name="onDate">The reference date.</param>
    /// <returns>The age in complete years.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="onDate" /> is earlier than <paramref name="birthDate" />.
    /// </exception>
    public static int Age(this DateTime birthDate, DateTime onDate)
    {
        if (onDate.Date < birthDate.Date)
            throw new ArgumentOutOfRangeException(nameof(onDate), onDate, "The reference date must be on or after the birth date.");

        int age = onDate.Year - birthDate.Year;
        if (onDate.Month < birthDate.Month || (onDate.Month == birthDate.Month && onDate.Day < birthDate.Day))
            age--;

        return age;
    }

    /// <summary>
    ///     Adds business days while skipping weekends.
    /// </summary>
    /// <param name="value">The starting date and time.</param>
    /// <param name="businessDays">The number of business days to add. Negative values move backwards.</param>
    /// <returns>The resulting date and time.</returns>
    public static DateTime AddBusinessDays(this DateTime value, int businessDays)
    {
        if (businessDays == 0)
            return value;

        int step = Math.Sign(businessDays);
        int remaining = Math.Abs(businessDays);
        DateTime result = value;
        while (remaining > 0)
        {
            result = result.AddDays(step);
            if (!result.IsWeekend())
                remaining--;
        }

        return result;
    }

    /// <summary>
    ///     Returns the next business day after the date.
    /// </summary>
    /// <param name="value">The starting date and time.</param>
    /// <returns>The next weekday after the date.</returns>
    public static DateTime NextBusinessDay(this DateTime value)
    {
        DateTime result = value.AddDays(1);
        while (result.IsWeekend())
            result = result.AddDays(1);

        return result;
    }

    /// <summary>
    ///     Returns the next occurrence of the specified day of week strictly after the date.
    /// </summary>
    /// <param name="value">The starting date and time.</param>
    /// <param name="dayOfWeek">The day of week to find.</param>
    /// <returns>The next matching date at midnight.</returns>
    public static DateTime NextDayOfWeek(this DateTime value, DayOfWeek dayOfWeek)
    {
        int daysUntil = ((int) dayOfWeek - (int) value.DayOfWeek + 7) % 7;
        if (daysUntil == 0)
            daysUntil = 7;

        return value.Date.AddDays(daysUntil);
    }

    /// <summary>
    ///     Converts the date and time to a date-only value.
    /// </summary>
    /// <param name="value">The date and time to convert.</param>
    /// <returns>The date portion.</returns>
    public static DateOnly ToDateOnly(this DateTime value) =>
        DateOnly.FromDateTime(value);

    /// <summary>
    ///     Converts the date and time ticks to Unix time in seconds, treating the value as UTC.
    /// </summary>
    /// <param name="value">The date and time to convert.</param>
    /// <returns>The Unix timestamp in seconds.</returns>
    public static long ToUnixTimeSeconds(this DateTime value) =>
        new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)).ToUnixTimeSeconds();

    /// <summary>
    ///     Converts the date and time ticks to Unix time in milliseconds, treating the value as UTC.
    /// </summary>
    /// <param name="value">The date and time to convert.</param>
    /// <returns>The Unix timestamp in milliseconds.</returns>
    public static long ToUnixTimeMilliseconds(this DateTime value) =>
        new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

    /// <summary>
    ///     Determines whether two inclusive date ranges overlap.
    /// </summary>
    /// <param name="start">The first range start.</param>
    /// <param name="end">The first range end.</param>
    /// <param name="otherStart">The second range start.</param>
    /// <param name="otherEnd">The second range end.</param>
    /// <returns><c>true</c> when the ranges overlap; otherwise, <c>false</c>.</returns>
    public static bool Overlaps(this DateTime start, DateTime end, DateTime otherStart, DateTime otherEnd) =>
        start <= otherEnd && otherStart <= end;

    /// <summary>
    ///     Determines whether two date and time values fall on the same day.
    /// </summary>
    /// <param name="value">The first date and time.</param>
    /// <param name="other">The second date and time.</param>
    /// <returns><c>true</c> when both values have the same calendar date; otherwise, <c>false</c>.</returns>
    public static bool IsSameDay(this DateTime value, DateTime other) =>
        value.Date == other.Date;

    /// <summary>
    ///     Determines whether two date and time values fall in the same month and year.
    /// </summary>
    /// <param name="value">The first date and time.</param>
    /// <param name="other">The second date and time.</param>
    /// <returns><c>true</c> when both values have the same month and year; otherwise, <c>false</c>.</returns>
    public static bool IsSameMonth(this DateTime value, DateTime other) =>
        value.Year == other.Year && value.Month == other.Month;

    /// <summary>
    ///     Determines whether two date and time values fall in the same year.
    /// </summary>
    /// <param name="value">The first date and time.</param>
    /// <param name="other">The second date and time.</param>
    /// <returns><c>true</c> when both values have the same year; otherwise, <c>false</c>.</returns>
    public static bool IsSameYear(this DateTime value, DateTime other) =>
        value.Year == other.Year;

    /// <summary>
    ///     Returns the first instant of the hour.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The date and time with minutes, seconds, and fractional seconds set to zero.</returns>
    public static DateTime StartOfHour(this DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, 0, 0, value.Kind);

    /// <summary>
    ///     Returns the last instant of the hour.
    /// </summary>
    /// <param name="value">The date and time to inspect.</param>
    /// <returns>The date and time at the last tick of the hour.</returns>
    public static DateTime EndOfHour(this DateTime value) =>
        StartOfHour(value).AddHours(1).AddTicks(-1);
}