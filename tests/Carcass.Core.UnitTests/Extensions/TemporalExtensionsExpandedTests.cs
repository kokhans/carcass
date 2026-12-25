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

using Carcass.Core.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Extensions;

public sealed class TemporalExtensionsExpandedTests
{
    [Fact]
    public void GivenDateTime_WhenFindingYearAndQuarterBoundaries_ThenShouldReturnExpectedInstants()
    {
        // Given
        DateTime value = new(2026, 5, 18, 14, 35, 22, DateTimeKind.Utc);

        // When & Then
        value.StartOfYear().ShouldBe(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        value.EndOfYear().ShouldBe(new DateTime(2026, 12, 31, 23, 59, 59, DateTimeKind.Utc).AddTicks(9_999_999));
        value.StartOfQuarter().ShouldBe(new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc));
        value.EndOfQuarter().ShouldBe(new DateTime(2026, 6, 30, 23, 59, 59, DateTimeKind.Utc).AddTicks(9_999_999));
    }

    [Fact]
    public void GivenDateTime_WhenInspectingCalendarProperties_ThenShouldReturnExpectedResults()
    {
        // Given
        DateTime leapDay = new(2024, 2, 29);
        DateTime endOfMonth = new(2026, 2, 28);
        DateTime weekday = new(2026, 2, 20);

        // When & Then
        DateTime.IsLeapYear(leapDay.Year).ShouldBeTrue();
        leapDay.IsLeapDay().ShouldBeTrue();
        leapDay.IsFirstDayOfMonth().ShouldBeFalse();
        endOfMonth.IsLastDayOfMonth().ShouldBeTrue();
        endOfMonth.DaysInMonth().ShouldBe(28);
        weekday.IsWeekday().ShouldBeTrue();
        weekday.IsWeekend().ShouldBeFalse();
    }

    [Fact]
    public void GivenBirthDate_WhenCalculatingAge_ThenShouldReturnCompleteYears()
    {
        // Given
        DateTime birthDate = new(2000, 6, 15);

        // When & Then
        birthDate.Age(new DateTime(2026, 6, 14)).ShouldBe(25);
        birthDate.Age(new DateTime(2026, 6, 15)).ShouldBe(26);
        Should.Throw<ArgumentOutOfRangeException>(() => birthDate.Age(new DateTime(1999, 1, 1)));
    }

    [Fact]
    public void GivenWeekdayCalculations_WhenAddingBusinessDays_ThenShouldSkipWeekends()
    {
        // Given
        DateTime friday = new(2026, 2, 20, 9, 0, 0, DateTimeKind.Utc);

        // When & Then
        friday.AddBusinessDays(1).ShouldBe(new DateTime(2026, 2, 23, 9, 0, 0, DateTimeKind.Utc));
        friday.AddBusinessDays(-1).ShouldBe(new DateTime(2026, 2, 19, 9, 0, 0, DateTimeKind.Utc));
        friday.NextBusinessDay().ShouldBe(new DateTime(2026, 2, 23, 9, 0, 0, DateTimeKind.Utc));
        friday.NextDayOfWeek(DayOfWeek.Monday).ShouldBe(new DateTime(2026, 2, 23));
        friday.NextDayOfWeek(DayOfWeek.Friday).ShouldBe(new DateTime(2026, 2, 27));
    }

    [Fact]
    public void GivenDateTime_WhenConvertingToDateAndUnixTime_ThenShouldReturnExpectedValues()
    {
        // Given
        DateTime unixEpoch = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime value = new(2026, 2, 18, 12, 0, 0, DateTimeKind.Utc);

        // When & Then
        DateOnly.FromDateTime(value).ShouldBe(new DateOnly(2026, 2, 18));
        unixEpoch.ToUnixTimeSeconds().ShouldBe(0);
        unixEpoch.ToUnixTimeMilliseconds().ShouldBe(0);
        value.ToUnixTimeSeconds().ShouldBeGreaterThan(0);
    }

    [Fact]
    public void GivenDateRanges_WhenCheckingOverlap_ThenShouldDetectIntersection()
    {
        // Given
        DateTime start = new(2026, 1, 1);
        DateTime end = new(2026, 1, 10);

        // When & Then
        start.Overlaps(end, new DateTime(2026, 1, 5), new DateTime(2026, 1, 15)).ShouldBeTrue();
        start.Overlaps(end, new DateTime(2026, 1, 11), new DateTime(2026, 1, 15)).ShouldBeFalse();
    }

    [Fact]
    public void GivenDateTimeOffset_WhenFindingBoundaries_ThenShouldPreserveOffset()
    {
        // Given
        DateTimeOffset value = new(2026, 2, 18, 14, 35, 22, TimeSpan.FromHours(2));

        // When & Then
        value.StartOfWeek().ShouldBe(new DateTimeOffset(2026, 2, 16, 0, 0, 0, TimeSpan.FromHours(2)));
        value.EndOfWeek().ShouldBe(
            new DateTimeOffset(2026, 2, 22, 23, 59, 59, TimeSpan.FromHours(2)).AddTicks(9_999_999)
        );
        value.StartOfYear().ShouldBe(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(2)));
        value.EndOfYear().ShouldBe(
            new DateTimeOffset(2026, 12, 31, 23, 59, 59, TimeSpan.FromHours(2)).AddTicks(9_999_999)
        );
        value.IsWeekday().ShouldBeTrue();
        DateOnly.FromDateTime(value.DateTime).ShouldBe(new DateOnly(2026, 2, 18));
        TimeOnly.FromDateTime(value.DateTime).ShouldBe(new TimeOnly(14, 35, 22));
    }

    [Fact]
    public void GivenDateOnly_WhenInspectingBoundaries_ThenShouldReturnExpectedDates()
    {
        // Given
        DateOnly value = new(2026, 2, 18);

        // When & Then
        value.StartOfMonth().ShouldBe(new DateOnly(2026, 2, 1));
        value.EndOfMonth().ShouldBe(new DateOnly(2026, 2, 28));
        value.StartOfYear().ShouldBe(new DateOnly(2026, 1, 1));
        value.EndOfYear().ShouldBe(new DateOnly(2026, 12, 31));
        value.IsWeekday().ShouldBeTrue();
        value.IsFirstDayOfMonth().ShouldBeFalse();
        value.IsLastDayOfMonth().ShouldBeFalse();
        DateTime.DaysInMonth(value.Year, value.Month).ShouldBe(28);
    }

    [Fact]
    public void GivenDateOnly_WhenCalculatingAgeAndBusinessDays_ThenShouldReturnExpectedDates()
    {
        // Given
        DateOnly birthDate = new(2000, 6, 15);
        DateOnly friday = new(2026, 2, 20);

        // When & Then
        birthDate.Age(new DateOnly(2026, 6, 14)).ShouldBe(25);
        birthDate.Age(new DateOnly(2026, 6, 15)).ShouldBe(26);
        Should.Throw<ArgumentOutOfRangeException>(() => birthDate.Age(new DateOnly(1999, 1, 1)));
        friday.AddBusinessDays(1).ShouldBe(new DateOnly(2026, 2, 23));
        friday.NextBusinessDay().ShouldBe(new DateOnly(2026, 2, 23));
        new DateOnly(2026, 2, 18).ToDateTimeOffset(new TimeOnly(12, 30), TimeSpan.FromHours(2))
            .ShouldBe(new DateTimeOffset(2026, 2, 18, 12, 30, 0, TimeSpan.FromHours(2)));
    }

    [Fact]
    public void GivenTimeOnly_WhenInspectingPeriodsAndRounding_ThenShouldReturnExpectedResults()
    {
        // Given
        TimeOnly time = new(10, 8);

        // When & Then
        new TimeOnly(10, 0).IsMorning().ShouldBeTrue();
        new TimeOnly(14, 0).IsAfternoon().ShouldBeTrue();
        new TimeOnly(20, 0).IsEvening().ShouldBeTrue();
        new TimeOnly(23, 0).IsBetween(new TimeOnly(22, 0), new TimeOnly(2, 0)).ShouldBeTrue();
        new TimeOnly(12, 0).IsBetween(new TimeOnly(22, 0), new TimeOnly(2, 0)).ShouldBeFalse();
        time.RoundToMinutes(15).ShouldBe(new TimeOnly(10, 15));
        new TimeOnly(10, 7).RoundToMinutes(15).ShouldBe(new TimeOnly(10, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => time.RoundToMinutes(0));
    }

    [Fact]
    public void GivenTimeSpan_WhenInspectingAndFormatting_ThenShouldReturnExpectedResults()
    {
        // When & Then
        TimeSpan.FromMinutes(1).IsPositive().ShouldBeTrue();
        TimeSpan.FromMinutes(-1).IsNegative().ShouldBeTrue();
        TimeSpan.Zero.IsZero().ShouldBeTrue();
        TimeSpan.Zero.ToHumanString().ShouldBe("0s");
        new TimeSpan(1, 2, 3, 4).ToHumanString().ShouldBe("1d 2h 3m 4s");
        TimeSpan.FromMinutes(-90).ToHumanString().ShouldBe("-1h 30m");
    }

    [Fact]
    public void GivenTimeSpan_WhenRoundingAndMultiplying_ThenShouldReturnExpectedValues()
    {
        // Given
        TimeSpan interval = TimeSpan.FromMinutes(15);
        TimeSpan value = TimeSpan.FromMinutes(40);

        // When & Then
        value.RoundTo(interval).ShouldBe(TimeSpan.FromMinutes(45));
        value.FloorTo(interval).ShouldBe(TimeSpan.FromMinutes(30));
        value.CeilingTo(interval).ShouldBe(TimeSpan.FromMinutes(45));
        TimeSpan.FromMinutes(2).Multiply(2.5d).ShouldBe(TimeSpan.FromMinutes(5));
        Should.Throw<ArgumentOutOfRangeException>(() => value.RoundTo(TimeSpan.Zero));
    }

    [Fact]
    public void GivenTimeSpans_WhenSummingAndAveraging_ThenShouldReturnExpectedValues()
    {
        // Given
        TimeSpan[] values = [TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(20), TimeSpan.FromMinutes(30)];

        // When & Then
        values.Sum().ShouldBe(TimeSpan.FromMinutes(60));
        values.Average().ShouldBe(TimeSpan.FromMinutes(20));
        Should.Throw<InvalidOperationException>(() => Array.Empty<TimeSpan>().Average());
    }

    [Fact]
    public void GivenComparableValues_WhenClampingAndComparing_ThenShouldReturnExpectedResults()
    {
        // When & Then
        5.Clamp(1, 10).ShouldBe(5);
        (-5).Clamp(1, 10).ShouldBe(1);
        50.Clamp(1, 10).ShouldBe(10);
        5.IsGreaterThan(4).ShouldBeTrue();
        5.IsGreaterThanOrEqualTo(5).ShouldBeTrue();
        5.IsLessThan(6).ShouldBeTrue();
        5.IsLessThanOrEqualTo(5).ShouldBeTrue();
        5.MaxWith(8).ShouldBe(8);
        5.MinWith(8).ShouldBe(5);
        Should.Throw<ArgumentException>(() => 5.Clamp(10, 1));
    }
}