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

using System.Numerics;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides generic numeric extension methods.
/// </summary>
public static class NumericExtensions
{
    /// <summary>
    ///     Determines whether the value is greater than zero.
    /// </summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the value is greater than zero; otherwise, <c>false</c>.</returns>
    public static bool IsPositive<T>(this T value) where T : INumber<T> =>
        value > T.Zero;

    /// <summary>
    ///     Determines whether the value is less than zero.
    /// </summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the value is less than zero; otherwise, <c>false</c>.</returns>
    public static bool IsNegative<T>(this T value) where T : INumber<T> =>
        value < T.Zero;

    /// <summary>
    ///     Determines whether the value equals zero.
    /// </summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the value equals zero; otherwise, <c>false</c>.</returns>
    public static bool IsZero<T>(this T value) where T : INumber<T> =>
        value == T.Zero;

    /// <summary>
    ///     Determines whether the integer value is even.
    /// </summary>
    /// <typeparam name="T">The integer type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the value is even; otherwise, <c>false</c>.</returns>
    public static bool IsEven<T>(this T value) where T : IBinaryInteger<T> =>
        value % (T.One + T.One) == T.Zero;

    /// <summary>
    ///     Determines whether the integer value is odd.
    /// </summary>
    /// <typeparam name="T">The integer type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the value is odd; otherwise, <c>false</c>.</returns>
    public static bool IsOdd<T>(this T value) where T : IBinaryInteger<T> =>
        !value.IsEven();

    /// <summary>
    ///     Returns the absolute difference between two numeric values.
    /// </summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The first value.</param>
    /// <param name="other">The second value.</param>
    /// <returns>The non-negative difference between the values.</returns>
    public static T AbsoluteDifference<T>(this T value, T other) where T : INumber<T> =>
        value >= other ? value - other : other - value;

    /// <summary>
    ///     Returns the square of the numeric value.
    /// </summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The value to square.</param>
    /// <returns>The squared value.</returns>
    public static T Square<T>(this T value) where T : INumber<T> =>
        value * value;

    /// <summary>
    ///     Calculates the percentage of the total represented by the value.
    /// </summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The part value.</param>
    /// <param name="total">The total value.</param>
    /// <returns>The percentage, or zero when the total is zero.</returns>
    public static T PercentageOf<T>(this T value, T total) where T : INumber<T> =>
        total == T.Zero ? T.Zero : value * T.CreateChecked(100) / total;
}