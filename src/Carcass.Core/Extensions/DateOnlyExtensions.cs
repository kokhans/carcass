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
    ///     Determines whether the date falls on a Saturday or Sunday.
    /// </summary>
    /// <param name="value">The date to inspect.</param>
    /// <returns><c>true</c> when the date is a weekend day; otherwise, <c>false</c>.</returns>
    public static bool IsWeekend(this DateOnly value) =>
        value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
}