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
}