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
///     Provides statistical extension methods for numeric sequences.
/// </summary>
public static class StatisticsExtensions
{
    /// <summary>
    ///     Computes the median of a sequence of double values.
    /// </summary>
    /// <param name="source">The values to inspect.</param>
    /// <returns>The median value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the sequence is empty.</exception>
    public static double Median(this IEnumerable<double> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        double[] values = source.OrderBy(value => value).ToArray();
        if (values.Length == 0)
            throw new InvalidOperationException("The sequence contains no elements.");

        int middle = values.Length / 2;
        return values.Length % 2 == 0
            ? (values[middle - 1] + values[middle]) / 2d
            : values[middle];
    }

    /// <summary>
    ///     Computes the median of a sequence of decimal values.
    /// </summary>
    /// <param name="source">The values to inspect.</param>
    /// <returns>The median value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the sequence is empty.</exception>
    public static decimal Median(this IEnumerable<decimal> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        decimal[] values = source.OrderBy(value => value).ToArray();
        if (values.Length == 0)
            throw new InvalidOperationException("The sequence contains no elements.");

        int middle = values.Length / 2;
        return values.Length % 2 == 0
            ? (values[middle - 1] + values[middle]) / 2m
            : values[middle];
    }

    /// <summary>
    ///     Computes the population variance of a sequence of double values.
    /// </summary>
    /// <param name="source">The values to inspect.</param>
    /// <returns>The population variance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the sequence is empty.</exception>
    public static double Variance(this IEnumerable<double> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        double[] values = source.ToArray();
        if (values.Length == 0)
            throw new InvalidOperationException("The sequence contains no elements.");

        double mean = values.Average();
        double sum = 0d;
        foreach (double value in values)
        {
            double difference = value - mean;
            sum += difference * difference;
        }

        return sum / values.Length;
    }

    /// <summary>
    ///     Computes the standard deviation of a sequence of double values.
    /// </summary>
    /// <param name="source">The values to inspect.</param>
    /// <param name="sample">Whether to use the sample standard deviation.</param>
    /// <returns>The standard deviation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the sequence has no values or has too few values for sample standard deviation.
    /// </exception>
    public static double StandardDeviation(this IEnumerable<double> source, bool sample = false)
    {
        ArgumentNullException.ThrowIfNull(source);

        double[] values = source.ToArray();
        int divisor = sample ? values.Length - 1 : values.Length;
        if (values.Length == 0 || divisor <= 0)
            throw new InvalidOperationException("The sequence contains too few elements.");

        double mean = values.Average();
        double sum = 0d;
        foreach (double value in values)
        {
            double difference = value - mean;
            sum += difference * difference;
        }

        return Math.Sqrt(sum / divisor);
    }

    /// <summary>
    ///     Computes the standard deviation of a sequence of decimal values.
    /// </summary>
    /// <param name="source">The values to inspect.</param>
    /// <param name="sample">Whether to use the sample standard deviation.</param>
    /// <returns>The standard deviation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the sequence has no values or has too few values for sample standard deviation.
    /// </exception>
    public static decimal StandardDeviation(this IEnumerable<decimal> source, bool sample = false)
    {
        ArgumentNullException.ThrowIfNull(source);

        decimal[] values = source.ToArray();
        int divisor = sample ? values.Length - 1 : values.Length;
        if (values.Length == 0 || divisor <= 0)
            throw new InvalidOperationException("The sequence contains too few elements.");

        decimal mean = values.Average();
        decimal sum = 0m;
        foreach (decimal value in values)
        {
            decimal difference = value - mean;
            sum += difference * difference;
        }

        return (decimal) Math.Sqrt((double) (sum / divisor));
    }

    /// <summary>
    ///     Computes a percentile of a sequence of double values using linear interpolation.
    /// </summary>
    /// <param name="source">The values to inspect.</param>
    /// <param name="percentile">The percentile from 0 through 100.</param>
    /// <returns>The percentile value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="percentile" /> is outside the 0 through 100 range.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when the sequence is empty.</exception>
    public static double Percentile(this IEnumerable<double> source, double percentile)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (percentile is < 0d or > 100d)
            throw new ArgumentOutOfRangeException(nameof(percentile), percentile, "The percentile must be between 0 and 100.");

        double[] values = source.OrderBy(value => value).ToArray();
        if (values.Length == 0)
            throw new InvalidOperationException("The sequence contains no elements.");

        double rank = percentile / 100d * (values.Length - 1);
        int lowerIndex = (int) Math.Floor(rank);
        int upperIndex = (int) Math.Ceiling(rank);
        if (lowerIndex == upperIndex)
            return values[lowerIndex];

        return values[lowerIndex] + (values[upperIndex] - values[lowerIndex]) * (rank - lowerIndex);
    }

    /// <summary>
    ///     Computes the product of a sequence of integers.
    /// </summary>
    /// <param name="source">The values to multiply.</param>
    /// <returns>The product, or one when the sequence is empty.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static int Product(this IEnumerable<int> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        int product = 1;
        foreach (int value in source)
            product = checked(product * value);

        return product;
    }

    /// <summary>
    ///     Computes the product of a sequence of 64-bit integers.
    /// </summary>
    /// <param name="source">The values to multiply.</param>
    /// <returns>The product, or one when the sequence is empty.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static long Product(this IEnumerable<long> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        long product = 1L;
        foreach (long value in source)
            product = checked(product * value);

        return product;
    }

    /// <summary>
    ///     Computes the product of a sequence of double values.
    /// </summary>
    /// <param name="source">The values to multiply.</param>
    /// <returns>The product, or one when the sequence is empty.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static double Product(this IEnumerable<double> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        double product = 1d;
        foreach (double value in source)
            product *= value;

        return product;
    }

    /// <summary>
    ///     Computes the product of a sequence of decimal values.
    /// </summary>
    /// <param name="source">The values to multiply.</param>
    /// <returns>The product, or one when the sequence is empty.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static decimal Product(this IEnumerable<decimal> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        decimal product = 1m;
        foreach (decimal value in source)
            product *= value;

        return product;
    }

    /// <summary>
    ///     Computes the sum of squares of a sequence of double values.
    /// </summary>
    /// <param name="source">The values to inspect.</param>
    /// <returns>The sum of squared values.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static double SumOfSquares(this IEnumerable<double> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        double sum = 0d;
        foreach (double value in source)
            sum += value * value;

        return sum;
    }

    /// <summary>
    ///     Computes the sum of squares of a sequence of decimal values.
    /// </summary>
    /// <param name="source">The values to inspect.</param>
    /// <returns>The sum of squared values.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    public static decimal SumOfSquares(this IEnumerable<decimal> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        decimal sum = 0m;
        foreach (decimal value in source)
            sum += value * value;

        return sum;
    }
}