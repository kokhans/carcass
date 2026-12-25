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
using Carcass.Core.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Extensions;

public sealed class NumericExtensionsExpandedTests
{
    [Fact]
    public void GivenIntegers_WhenInspectingParityAndBounds_ThenShouldReturnExpectedResults()
    {
        // When & Then
        4.IsEven().ShouldBeTrue();
        5.IsEven().ShouldBeFalse();
        5.IsOdd().ShouldBeTrue();
        (-3).IsOdd().ShouldBeTrue();
        0.IsEven().ShouldBeTrue();
        (-4L).IsEven().ShouldBeTrue();
        5L.IsOdd().ShouldBeTrue();
    }

    [Fact]
    public void GivenNumbers_WhenSquaringAndCalculatingPercentages_ThenShouldReturnExpectedResults()
    {
        // When & Then
        5.Square().ShouldBe(25);
        2.5m.Square().ShouldBe(6.25m);
        25m.PercentageOf(200m).ShouldBe(12.5m);
        0m.PercentageOf(0m).ShouldBe(0m);
        1.PercentageOf(2).ShouldBe(50);
        (-5).AbsoluteDifference(5).ShouldBe(10);
    }

    [Fact]
    public void GivenIntegers_WhenCheckingPrime_ThenShouldDetectPrimeNumbers()
    {
        // When & Then
        1.IsPrime().ShouldBeFalse();
        2.IsPrime().ShouldBeTrue();
        3.IsPrime().ShouldBeTrue();
        4.IsPrime().ShouldBeFalse();
        97.IsPrime().ShouldBeTrue();
        (-7).IsPrime().ShouldBeFalse();
        2L.IsPrime().ShouldBeTrue();
        9L.IsPrime().ShouldBeFalse();
    }

    [Fact]
    public void GivenIntegers_WhenFormattingOrdinal_ThenShouldUseCorrectSuffix()
    {
        // When & Then
        1.ToOrdinal().ShouldBe("1st");
        2.ToOrdinal().ShouldBe("2nd");
        3.ToOrdinal().ShouldBe("3rd");
        4.ToOrdinal().ShouldBe("4th");
        11.ToOrdinal().ShouldBe("11th");
        12.ToOrdinal().ShouldBe("12th");
        13.ToOrdinal().ShouldBe("13th");
        21.ToOrdinal().ShouldBe("21st");
        11L.ToOrdinal().ShouldBe("11th");
        22L.ToOrdinal().ShouldBe("22nd");
    }

    [Fact]
    public void GivenColumnNumber_WhenConvertingToExcelName_ThenShouldReturnExpectedName()
    {
        // When & Then
        1.ToExcelColumnName().ShouldBe("A");
        26.ToExcelColumnName().ShouldBe("Z");
        27.ToExcelColumnName().ShouldBe("AA");
        52.ToExcelColumnName().ShouldBe("AZ");
        703.ToExcelColumnName().ShouldBe("AAA");
        Should.Throw<ArgumentOutOfRangeException>(() => 0.ToExcelColumnName());
    }

    [Fact]
    public void GivenCount_WhenExecutingTimes_ThenShouldRunExpectedNumberOfIterations()
    {
        // Given
        int calls = 0;
        List<int> indexes = [];

        // When
        3.Times(() => calls++);
        3.Times(indexes.Add);

        // Then
        calls.ShouldBe(3);
        indexes.ShouldBe([0, 1, 2]);
        Should.Throw<ArgumentOutOfRangeException>(() => (-1).Times(() => { }));
        Should.Throw<ArgumentNullException>(() => 1.Times((Action) null!));
    }

    [Fact]
    public void GivenRangeEndpoints_WhenCreatingRange_ThenShouldSupportAscendingAndDescendingRanges()
    {
        // When & Then
        2.RangeTo(5).ShouldBe([2, 3, 4, 5]);
        5.RangeTo(2).ShouldBe([5, 4, 3, 2]);
        2.RangeTo(2).ShouldBe([2]);
    }

    [Fact]
    public void GivenIntegers_WhenCalculatingDivisibilityAndCommonMultiples_ThenShouldReturnExpectedResults()
    {
        // When & Then
        12.IsDivisibleBy(3).ShouldBeTrue();
        12.IsDivisibleBy(5).ShouldBeFalse();
        Should.Throw<DivideByZeroException>(() => 12.IsDivisibleBy(0));
        12.GreatestCommonDivisor(18).ShouldBe(6);
        12.LeastCommonMultiple(18).ShouldBe(36);
        0.LeastCommonMultiple(5).ShouldBe(0);
    }

    [Fact]
    public void GivenIntAndLong_WhenConvertingToGuid_ThenShouldBeDeterministic()
    {
        // When & Then
        42.ToGuid().ShouldBe(42.ToGuid());
        42.ToGuid().ShouldNotBe(43.ToGuid());
        long value = 42;
        value.ToGuid().ShouldBe(value.ToGuid());
        long largeValue = (long) int.MaxValue + 1;
        largeValue.ToGuid().ShouldBe(largeValue.ToGuid());
        largeValue.ToGuid().ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void GivenByteCount_WhenFormattingFileSize_ThenShouldUseExpectedUnits()
    {
        // When & Then
        0L.ToFileSize(CultureInfo.InvariantCulture).ShouldBe("0 B");
        1024L.ToFileSize(CultureInfo.InvariantCulture).ShouldBe("1 KB");
        1536L.ToFileSize(CultureInfo.InvariantCulture).ShouldBe("1.5 KB");
        1048576L.ToFileSize(CultureInfo.InvariantCulture).ShouldBe("1 MB");
        Should.Throw<ArgumentOutOfRangeException>(() =>
            (-1L).ToFileSize(CultureInfo.InvariantCulture)
        );
    }

    [Fact]
    public void GivenDecimals_WhenInspectingAndRounding_ThenShouldReturnExpectedResults()
    {
        // When & Then
        1.00m.IsApproximatelyEqual(1.005m).ShouldBeTrue();
        1.00m.IsApproximatelyEqual(1.02m).ShouldBeFalse();
        25m.PercentageOf(200m).ShouldBe(12.5m);
        0m.PercentageOf(0m).ShouldBe(0m);
        12.3400m.RemoveTrailingZeros().ToString(CultureInfo.InvariantCulture).ShouldBe("12.34");
        12.5m.ToPercentageString().ShouldBe("12.50%");
        12.345m.RoundToNearest(0.01m).ShouldBe(12.35m);
        Should.Throw<ArgumentOutOfRangeException>(() => 1m.RoundToNearest(0m));
    }

    [Fact]
    public void GivenDoubles_WhenInspectingAndClamping_ThenShouldReturnExpectedResults()
    {
        // When & Then
        1.0d.IsApproximatelyEqual(1.0d + 1e-10).ShouldBeTrue();
        double.NaN.IsApproximatelyEqual(double.NaN).ShouldBeFalse();
        25d.PercentageOf(200d).ShouldBe(12.5d);
        0d.PercentageOf(0d).ShouldBe(0d);
        5d.Clamp(1d, 10d).ShouldBe(5d);
        (-1d).Clamp(1d, 10d).ShouldBe(1d);
        Should.Throw<ArgumentException>(() => 5d.Clamp(10d, 1d));
    }

    [Fact]
    public void GivenStatisticalSequences_WhenCalculatingMedian_ThenShouldReturnExpectedValues()
    {
        // Given
        double[] odd = [1d, 5d, 2d, 4d, 3d];
        double[] even = [1d, 2d, 3d, 4d];
        decimal[] decimalValues = [1m, 2m, 3m, 4m];

        // When & Then
        odd.Median().ShouldBe(3d);
        even.Median().ShouldBe(2.5d);
        decimalValues.Median().ShouldBe(2.5m);
        Should.Throw<InvalidOperationException>(() => Array.Empty<double>().Median());
    }

    [Fact]
    public void GivenStatisticalSequences_WhenCalculatingVarianceAndStandardDeviation_ThenShouldReturnExpectedValues()
    {
        // Given
        double[] values = [2d, 4d, 4d, 4d, 5d, 5d, 7d, 9d];

        // When & Then
        values.Variance().ShouldBe(4d, 0.0001d);
        values.StandardDeviation().ShouldBe(2d, 0.0001d);
        values.StandardDeviation(sample: true).ShouldBe(2.13809d, 0.0001d);
        decimal[] decimalValues = [2m, 4m, 4m, 4m, 5m, 5m, 7m, 9m];
        double[] singleValue = [1d];
        decimalValues.StandardDeviation().ShouldBe(2m, 0.0001m);
        Should.Throw<InvalidOperationException>(() => Array.Empty<double>().StandardDeviation());
        Should.Throw<InvalidOperationException>(() => singleValue.StandardDeviation(sample: true));
    }

    [Fact]
    public void GivenStatisticalSequence_WhenCalculatingPercentile_ThenShouldInterpolate()
    {
        // Given
        double[] values = [1d, 2d, 3d, 4d];

        // When & Then
        values.Percentile(0d).ShouldBe(1d);
        values.Percentile(50d).ShouldBe(2.5d);
        values.Percentile(100d).ShouldBe(4d);
        Should.Throw<ArgumentOutOfRangeException>(() => values.Percentile(101d));
    }
}