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

public sealed class TemporalExtensionsTests
{
    [Fact]
    public void GivenDateTime_WhenFindingBoundaries_ThenShouldPreserveKindAndUseInclusiveEnds()
    {
        // Given
        DateTime value = new(2026, 2, 18, 14, 35, 22, DateTimeKind.Utc);

        // When & Then
        value.StartOfDay().ShouldBe(new DateTime(2026, 2, 18, 0, 0, 0, DateTimeKind.Utc));
        value.EndOfDay().ShouldBe(new DateTime(2026, 2, 18, 23, 59, 59, DateTimeKind.Utc).AddTicks(9_999_999));
        value.StartOfMonth().ShouldBe(new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
        value.EndOfMonth().ShouldBe(new DateTime(2026, 2, 28, 23, 59, 59, DateTimeKind.Utc).AddTicks(9_999_999));
        value.StartOfWeek().ShouldBe(new DateTime(2026, 2, 16, 0, 0, 0, DateTimeKind.Utc));
        value.EndOfWeek().ShouldBe(new DateTime(2026, 2, 22, 23, 59, 59, DateTimeKind.Utc).AddTicks(9_999_999));
    }

    [Fact]
    public void GivenWeekendDates_WhenInspecting_ThenShouldDetectWeekend()
    {
        // When & Then
        new DateTime(2026, 2, 21).IsWeekend().ShouldBeTrue();
        new DateTime(2026, 2, 22).IsWeekend().ShouldBeTrue();
        new DateTime(2026, 2, 20).IsWeekend().ShouldBeFalse();
    }

    [Fact]
    public void GivenDateTimeOffset_WhenFindingBoundaries_ThenShouldPreserveOffset()
    {
        // Given
        DateTimeOffset value = new(2026, 2, 18, 14, 35, 22, TimeSpan.FromHours(2));

        // When & Then
        value.StartOfDay().ShouldBe(new DateTimeOffset(2026, 2, 18, 0, 0, 0, TimeSpan.FromHours(2)));
        value.EndOfDay().ShouldBe(
            new DateTimeOffset(2026, 2, 18, 23, 59, 59, TimeSpan.FromHours(2)).AddTicks(9_999_999)
        );
        value.StartOfMonth().ShouldBe(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.FromHours(2)));
        value.EndOfMonth().ShouldBe(
            new DateTimeOffset(2026, 2, 28, 23, 59, 59, TimeSpan.FromHours(2)).AddTicks(9_999_999)
        );
        value.EndOfDay().Offset.ShouldBe(TimeSpan.FromHours(2));
        new DateTimeOffset(2026, 2, 21, 0, 0, 0, TimeSpan.Zero).IsWeekend().ShouldBeTrue();
    }

    [Fact]
    public void GivenDateOnly_WhenFindingWeekBounds_ThenShouldUseConfiguredFirstDay()
    {
        // Given
        DateOnly value = new(2026, 2, 18);

        // When & Then
        value.StartOfWeek().ShouldBe(new DateOnly(2026, 2, 16));
        value.EndOfWeek().ShouldBe(new DateOnly(2026, 2, 22));
        value.StartOfWeek(DayOfWeek.Sunday).ShouldBe(new DateOnly(2026, 2, 15));
        value.EndOfWeek(DayOfWeek.Sunday).ShouldBe(new DateOnly(2026, 2, 21));
        value.IsWeekend().ShouldBeFalse();
        new DateOnly(2026, 2, 22).IsWeekend().ShouldBeTrue();
    }

    [Fact]
    public void GivenComparableValues_WhenCheckingBetween_ThenShouldIncludeBounds()
    {
        // When & Then
        5.IsBetween(1, 10).ShouldBeTrue();
        1.IsBetween(1, 10).ShouldBeTrue();
        10.IsBetween(1, 10).ShouldBeTrue();
        0.IsBetween(1, 10).ShouldBeFalse();
        5.IsBetween(10, 1).ShouldBeFalse();
        "beta".IsBetween("alpha", "gamma").ShouldBeTrue();
        new TimeOnly(12, 0).IsBetween(new TimeOnly(9, 0), new TimeOnly(17, 0)).ShouldBeTrue();
    }
}