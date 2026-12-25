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
///     Provides extension methods for comparable values.
/// </summary>
public static class ComparableExtensions
{
    /// <summary>
    ///     Determines whether the value falls within the inclusive bounds.
    /// </summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="value">The value to test.</param>
    /// <param name="lowerBound">The inclusive lower bound.</param>
    /// <param name="upperBound">The inclusive upper bound.</param>
    /// <returns>
    ///     <c>true</c> when the value is greater than or equal to the lower bound and less than or equal to the upper
    ///     bound; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsBetween<T>(this T value, T lowerBound, T upperBound) where T : IComparable<T> =>
        value.CompareTo(lowerBound) >= 0 && value.CompareTo(upperBound) <= 0;

    /// <summary>
    ///     Clamps the value to the inclusive range.
    /// </summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="value">The value to clamp.</param>
    /// <param name="min">The inclusive minimum.</param>
    /// <param name="max">The inclusive maximum.</param>
    /// <returns>The clamped value.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="min" /> is greater than <paramref name="max" />.</exception>
    public static T Clamp<T>(this T value, T min, T max) where T : IComparable<T>
    {
        if (min.CompareTo(max) > 0)
            throw new ArgumentException("The minimum value cannot be greater than the maximum value.", nameof(min));

        if (value.CompareTo(min) < 0)
            return min;

        return value.CompareTo(max) > 0 ? max : value;
    }

    /// <summary>
    ///     Determines whether the value is greater than the other value.
    /// </summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="value">The first value.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns><c>true</c> when the value is greater than the other value; otherwise, <c>false</c>.</returns>
    public static bool IsGreaterThan<T>(this T value, T other) where T : IComparable<T> =>
        value.CompareTo(other) > 0;

    /// <summary>
    ///     Determines whether the value is greater than or equal to the other value.
    /// </summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="value">The first value.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns><c>true</c> when the value is greater than or equal to the other value; otherwise, <c>false</c>.</returns>
    public static bool IsGreaterThanOrEqualTo<T>(this T value, T other) where T : IComparable<T> =>
        value.CompareTo(other) >= 0;

    /// <summary>
    ///     Determines whether the value is less than the other value.
    /// </summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="value">The first value.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns><c>true</c> when the value is less than the other value; otherwise, <c>false</c>.</returns>
    public static bool IsLessThan<T>(this T value, T other) where T : IComparable<T> =>
        value.CompareTo(other) < 0;

    /// <summary>
    ///     Determines whether the value is less than or equal to the other value.
    /// </summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="value">The first value.</param>
    /// <param name="other">The value to compare with.</param>
    /// <returns><c>true</c> when the value is less than or equal to the other value; otherwise, <c>false</c>.</returns>
    public static bool IsLessThanOrEqualTo<T>(this T value, T other) where T : IComparable<T> =>
        value.CompareTo(other) <= 0;

    /// <summary>
    ///     Returns the larger of two values.
    /// </summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="value">The first value.</param>
    /// <param name="other">The second value.</param>
    /// <returns>The larger value.</returns>
    public static T MaxWith<T>(this T value, T other) where T : IComparable<T> =>
        value.CompareTo(other) >= 0 ? value : other;

    /// <summary>
    ///     Returns the smaller of two values.
    /// </summary>
    /// <typeparam name="T">The type of the compared values.</typeparam>
    /// <param name="value">The first value.</param>
    /// <param name="other">The second value.</param>
    /// <returns>The smaller value.</returns>
    public static T MinWith<T>(this T value, T other) where T : IComparable<T> =>
        value.CompareTo(other) <= 0 ? value : other;
}