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

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for decimal values.
/// </summary>
public static class DecimalExtensions
{
    /// <summary>
    ///     Determines whether two decimal values are approximately equal within the tolerance.
    /// </summary>
    /// <param name="value">The first value.</param>
    /// <param name="other">The second value.</param>
    /// <param name="tolerance">The maximum allowed difference.</param>
    /// <returns><c>true</c> when the difference is within the tolerance; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="tolerance" /> is negative.</exception>
    public static bool IsApproximatelyEqual(this decimal value, decimal other, decimal tolerance = 0.01m)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tolerance);

        return Math.Abs(value - other) <= tolerance;
    }

    /// <summary>
    ///     Calculates the percentage of the total represented by the value.
    /// </summary>
    /// <param name="value">The part value.</param>
    /// <param name="total">The total value.</param>
    /// <returns>The percentage, or zero when the total is zero.</returns>
    public static decimal PercentageOf(this decimal value, decimal total) =>
        total == 0m ? 0m : value / total * 100m;

    /// <summary>
    ///     Removes insignificant trailing zeros from the decimal representation.
    /// </summary>
    /// <param name="value">The decimal value.</param>
    /// <returns>The normalized decimal value.</returns>
    public static decimal RemoveTrailingZeros(this decimal value)
    {
        int[] bits = decimal.GetBits(value);
        bool isNegative = (bits[3] & int.MinValue) != 0;
        int scale = (bits[3] >> 16) & 0xFF;
        UInt128 mantissa = ((UInt128) (uint) bits[2] << 64) |
                           ((UInt128) (uint) bits[1] << 32) |
                           (uint) bits[0];

        while (scale > 0 && mantissa % 10 == 0)
        {
            mantissa /= 10;
            scale--;
        }

        return new decimal(
            (int) (uint) mantissa,
            (int) (uint) (mantissa >> 32),
            (int) (uint) (mantissa >> 64),
            isNegative,
            (byte) scale
        );
    }

    /// <summary>
    ///     Formats the value as a percentage string using the invariant culture.
    /// </summary>
    /// <param name="value">The percentage value.</param>
    /// <param name="decimals">The number of fractional digits.</param>
    /// <returns>The formatted percentage string.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="decimals" /> is negative.</exception>
    public static string ToPercentageString(this decimal value, int decimals = 2)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(decimals);

        return value.ToString($"F{decimals}", CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>
    ///     Rounds the value to the nearest multiple of the step.
    /// </summary>
    /// <param name="value">The value to round.</param>
    /// <param name="step">The positive rounding step.</param>
    /// <returns>The rounded value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="step" /> is not positive.</exception>
    public static decimal RoundToNearest(this decimal value, decimal step)
    {
        if (step <= 0m)
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be positive.");

        return Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
    }
}