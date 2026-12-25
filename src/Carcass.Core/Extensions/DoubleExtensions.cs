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
///     Provides extension methods for double-precision values.
/// </summary>
public static class DoubleExtensions
{
    /// <summary>
    ///     Determines whether two values are approximately equal within the tolerance.
    /// </summary>
    /// <param name="value">The first value.</param>
    /// <param name="other">The second value.</param>
    /// <param name="tolerance">The maximum allowed difference.</param>
    /// <returns><c>true</c> when the difference is within the tolerance; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="tolerance" /> is negative.</exception>
    public static bool IsApproximatelyEqual(this double value, double other, double tolerance = 1e-9)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tolerance);

        if (double.IsNaN(value) || double.IsNaN(other))
            return false;

        return Math.Abs(value - other) <= tolerance;
    }

    /// <summary>
    ///     Calculates the percentage of the total represented by the value.
    /// </summary>
    /// <param name="value">The part value.</param>
    /// <param name="total">The total value.</param>
    /// <returns>The percentage, or zero when the total is zero.</returns>
    public static double PercentageOf(this double value, double total) =>
        total == 0d ? 0d : value / total * 100d;

    /// <summary>
    ///     Clamps the double value to the inclusive range.
    /// </summary>
    /// <param name="value">The value to clamp.</param>
    /// <param name="min">The inclusive minimum.</param>
    /// <param name="max">The inclusive maximum.</param>
    /// <returns>The clamped value.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="min" /> is greater than <paramref name="max" />.</exception>
    public static double Clamp(this double value, double min, double max)
    {
        if (min > max)
            throw new ArgumentException("The minimum value cannot be greater than the maximum value.", nameof(min));

        if (value < min)
            return min;

        return value > max ? max : value;
    }
}