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
///     Provides extension methods for date-only values.
/// </summary>
public static class DateOnlyExtensions
{
    /// <summary>
    ///     Returns the first date of the week.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <param name="firstDayOfWeek">The first day of the week. Defaults to Monday.</param>
    /// <returns>The first date of the week.</returns>
    public static DateOnly StartOfWeek(this DateOnly value, DayOfWeek firstDayOfWeek = DayOfWeek.Monday)
    {
        int offset = ((int) value.DayOfWeek - (int) firstDayOfWeek + 7) % 7;
        return value.AddDays(-offset);
    }

    /// <summary>
    ///     Returns the last date of the week.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <param name="firstDayOfWeek">The first day of the week. Defaults to Monday.</param>
    /// <returns>The last date of the week.</returns>
    public static DateOnly EndOfWeek(this DateOnly value, DayOfWeek firstDayOfWeek = DayOfWeek.Monday) =>
        StartOfWeek(value, firstDayOfWeek).AddDays(6);

    /// <summary>
    ///     Returns the first date of the month.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns>The first date of the month.</returns>
    public static DateOnly StartOfMonth(this DateOnly value) =>
        new(value.Year, value.Month, 1);

    /// <summary>
    ///     Returns the last date of the month.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns>The last date of the month.</returns>
    public static DateOnly EndOfMonth(this DateOnly value) =>
        new(value.Year, value.Month, DateTime.DaysInMonth(value.Year, value.Month));

    /// <summary>
    ///     Returns the first date of the year.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns>The first date of the year.</returns>
    public static DateOnly StartOfYear(this DateOnly value) =>
        new(value.Year, 1, 1);

    /// <summary>
    ///     Returns the last date of the year.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns>The last date of the year.</returns>
    public static DateOnly EndOfYear(this DateOnly value) =>
        new(value.Year, 12, 31);

    /// <summary>
    ///     Determines whether the date falls on a Saturday or Sunday.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns><c>true</c> when the date is a weekend day; otherwise, <c>false</c>.</returns>
    public static bool IsWeekend(this DateOnly value) =>
        value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>
    ///     Determines whether the date falls on a weekday.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns><c>true</c> when the date is Monday through Friday; otherwise, <c>false</c>.</returns>
    public static bool IsWeekday(this DateOnly value) =>
        !value.IsWeekend();

    /// <summary>
    ///     Determines whether the date is the first day of its month.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns><c>true</c> when the day equals one; otherwise, <c>false</c>.</returns>
    public static bool IsFirstDayOfMonth(this DateOnly value) =>
        value.Day == 1;

    /// <summary>
    ///     Determines whether the date is the last day of its month.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns><c>true</c> when the date is the last day of the month; otherwise, <c>false</c>.</returns>
    public static bool IsLastDayOfMonth(this DateOnly value) =>
        value.Day == DateTime.DaysInMonth(value.Year, value.Month);

    /// <summary>
    ///     Returns the number of days in the month containing the date.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns>The number of days in the month.</returns>
    public static int DaysInMonth(this DateOnly value) =>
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
    public static int Age(this DateOnly birthDate, DateOnly onDate)
    {
        if (onDate < birthDate)
            throw new ArgumentOutOfRangeException(nameof(onDate), onDate, "The reference date must be on or after the birth date.");

        int age = onDate.Year - birthDate.Year;
        if (onDate.Month < birthDate.Month || (onDate.Month == birthDate.Month && onDate.Day < birthDate.Day))
            age--;

        return age;
    }

    /// <summary>
    ///     Adds business days while skipping weekends.
    /// </summary>
    /// <param name="value">The starting date.</param>
    /// <param name="businessDays">The number of business days to add. Negative values move backwards.</param>
    /// <returns>The resulting date.</returns>
    public static DateOnly AddBusinessDays(this DateOnly value, int businessDays)
    {
        if (businessDays == 0)
            return value;

        int step = Math.Sign(businessDays);
        int remaining = Math.Abs(businessDays);
        DateOnly result = value;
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
    /// <param name="value">The starting date.</param>
    /// <returns>The next weekday after the date.</returns>
    public static DateOnly NextBusinessDay(this DateOnly value)
    {
        DateOnly result = value.AddDays(1);
        while (result.IsWeekend())
            result = result.AddDays(1);

        return result;
    }

    /// <summary>
    ///     Combines the date with a time and offset.
    /// </summary>
    /// <param name="date">The date portion.</param>
    /// <param name="time">The time portion.</param>
    /// <param name="offset">The time zone offset.</param>
    /// <returns>The combined date and time with offset.</returns>
    public static DateTimeOffset ToDateTimeOffset(this DateOnly date, TimeOnly time, TimeSpan offset) =>
        new(date.ToDateTime(time), offset);

    /// <summary>
    ///     Determines whether two dates fall in the same month and year.
    /// </summary>
    /// <param name="value">The first date.</param>
    /// <param name="other">The second date.</param>
    /// <returns><c>true</c> when both dates have the same month and year; otherwise, <c>false</c>.</returns>
    public static bool IsSameMonth(this DateOnly value, DateOnly other) =>
        value.Year == other.Year && value.Month == other.Month;

    /// <summary>
    ///     Determines whether two dates fall in the same year.
    /// </summary>
    /// <param name="value">The first date.</param>
    /// <param name="other">The second date.</param>
    /// <returns><c>true</c> when both dates have the same year; otherwise, <c>false</c>.</returns>
    public static bool IsSameYear(this DateOnly value, DateOnly other) =>
        value.Year == other.Year;

    /// <summary>
    ///     Returns the first date of the quarter containing the date.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns>The first date of the quarter.</returns>
    public static DateOnly StartOfQuarter(this DateOnly value)
    {
        int quarterMonth = ((value.Month - 1) / 3) * 3 + 1;
        return new DateOnly(value.Year, quarterMonth, 1);
    }

    /// <summary>
    ///     Returns the last date of the quarter containing the date.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns>The last date of the quarter.</returns>
    public static DateOnly EndOfQuarter(this DateOnly value) =>
        StartOfQuarter(value).AddMonths(3).AddDays(-1);
}