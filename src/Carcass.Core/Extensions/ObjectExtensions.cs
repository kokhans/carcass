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
///     Provides extension methods for arbitrary values, null handling, and fluent actions.
/// </summary>
public static class ObjectExtensions
{
    /// <summary>
    ///     Determines whether the value equals the default value of its type.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <returns><c>true</c> when the value equals the default value; otherwise, <c>false</c>.</returns>
    public static bool IsDefault<T>(this T value) =>
        EqualityComparer<T>.Default.Equals(value, default!);

    /// <summary>
    ///     Determines whether the object is null.
    /// </summary>
    /// <param name="value">The object to inspect.</param>
    /// <returns><c>true</c> when the object is null; otherwise, <c>false</c>.</returns>
    public static bool IsNull(this object? value) =>
        value is null;

    /// <summary>
    ///     Determines whether the object is not null.
    /// </summary>
    /// <param name="value">The object to inspect.</param>
    /// <returns><c>true</c> when the object is not null; otherwise, <c>false</c>.</returns>
    public static bool IsNotNull(this object? value) =>
        value is not null;

    /// <summary>
    ///     Determines whether two references point to the same object.
    /// </summary>
    /// <param name="value">The first object.</param>
    /// <param name="other">The second object.</param>
    /// <returns><c>true</c> when both references point to the same object; otherwise, <c>false</c>.</returns>
    public static bool IsSameReferenceAs(this object? value, object? other) =>
        ReferenceEquals(value, other);

    /// <summary>
    ///     Returns a fallback value when the object is null.
    /// </summary>
    /// <typeparam name="T">The reference type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <param name="defaultValue">The fallback value.</param>
    /// <returns>The original value when not null; otherwise, <paramref name="defaultValue" />.</returns>
    public static T DefaultIfNull<T>(this T? value, T defaultValue) where T : class =>
        value ?? defaultValue;

    /// <summary>
    ///     Executes an action when the reference value is not null.
    /// </summary>
    /// <typeparam name="T">The reference type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <param name="action">The action to execute.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    public static void IfNotNull<T>(this T? value, Action<T> action) where T : class
    {
        ArgumentNullException.ThrowIfNull(action);

        if (value is not null)
            action(value);
    }

    /// <summary>
    ///     Executes an action when the nullable value is not null.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <param name="action">The action to execute.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    public static void IfNotNull<T>(this T? value, Action<T> action) where T : struct
    {
        ArgumentNullException.ThrowIfNull(action);

        if (value.HasValue)
            action(value.Value);
    }

    /// <summary>
    ///     Selects a value when the reference value is not null or returns a fallback value.
    /// </summary>
    /// <typeparam name="T">The reference type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <param name="selector">The selection function.</param>
    /// <param name="defaultValue">The value returned when the source is null.</param>
    /// <returns>The selected value or <paramref name="defaultValue" />.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector" /> is null.</exception>
    public static TResult IfNotNull<T, TResult>(
        this T? value,
        Func<T, TResult> selector,
        TResult defaultValue = default!
    ) where T : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return value is null ? defaultValue : selector(value);
    }

    /// <summary>
    ///     Selects a value when the nullable value is not null or returns a fallback value.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <param name="selector">The selection function.</param>
    /// <param name="defaultValue">The value returned when the source is null.</param>
    /// <returns>The selected value or <paramref name="defaultValue" />.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector" /> is null.</exception>
    public static TResult IfNotNull<T, TResult>(
        this T? value,
        Func<T, TResult> selector,
        TResult defaultValue = default!
    ) where T : struct
    {
        ArgumentNullException.ThrowIfNull(selector);

        return value.HasValue ? selector(value.Value) : defaultValue;
    }

    /// <summary>
    ///     Passes the value through the specified function.
    /// </summary>
    /// <typeparam name="T">The input type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="value">The input value.</param>
    /// <param name="func">The function to apply.</param>
    /// <returns>The function result.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="func" /> is null.</exception>
    public static TResult Pipe<T, TResult>(this T value, Func<T, TResult> func)
    {
        ArgumentNullException.ThrowIfNull(func);

        return func(value);
    }

    /// <summary>
    ///     Executes an action against the value and returns the same value.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to return.</param>
    /// <param name="action">The action to execute.</param>
    /// <returns>The original value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    public static T Apply<T>(this T value, Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        action(value);
        return value;
    }

    /// <summary>
    ///     Executes an action against the value when the condition is true and returns the value.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to return.</param>
    /// <param name="condition">The condition that enables the action.</param>
    /// <param name="action">The action to execute.</param>
    /// <returns>The original value.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    public static T If<T>(this T value, bool condition, Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (condition)
            action(value);

        return value;
    }

    /// <summary>
    ///     Executes an action against the value when the predicate matches and returns the value.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to return.</param>
    /// <param name="predicate">The predicate that enables the action.</param>
    /// <param name="action">The action to execute.</param>
    /// <returns>The original value.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="predicate" /> or <paramref name="action" /> is null.
    /// </exception>
    public static T If<T>(this T value, Func<T, bool> predicate, Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(action);

        if (predicate(value))
            action(value);

        return value;
    }

    /// <summary>
    ///     Throws an exception when the predicate matches the value.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to inspect.</param>
    /// <param name="predicate">The predicate that triggers the exception.</param>
    /// <param name="exceptionFactory">The factory that creates the exception to throw.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="predicate" /> or <paramref name="exceptionFactory" /> is null.
    /// </exception>
    public static void ThrowIf<T>(
        this T value,
        Func<T, bool> predicate,
        Func<T, Exception> exceptionFactory
    )
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(exceptionFactory);

        if (predicate(value))
            throw exceptionFactory(value);
    }

    /// <summary>
    ///     Disposes the object when it implements <see cref="IDisposable" />.
    /// </summary>
    /// <param name="value">The object to dispose.</param>
    /// <returns><c>true</c> when the object was disposable; otherwise, <c>false</c>.</returns>
    public static bool TryDispose(this object? value)
    {
        if (value is not IDisposable disposable)
            return false;

        disposable.Dispose();
        return true;
    }

    /// <summary>
    ///     Determines whether the value is contained in the specified values.
    /// </summary>
    /// <typeparam name="T">The type of values.</typeparam>
    /// <param name="value">The value to locate.</param>
    /// <param name="values">The candidate values.</param>
    /// <returns><c>true</c> when the value equals any candidate; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool IsIn<T>(this T value, params T[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        EqualityComparer<T> comparer = EqualityComparer<T>.Default;
        foreach (T candidate in values)
        {
            if (comparer.Equals(value, candidate))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the value is not contained in the specified values.
    /// </summary>
    /// <typeparam name="T">The type of values.</typeparam>
    /// <param name="value">The value to locate.</param>
    /// <param name="values">The candidate values.</param>
    /// <returns><c>true</c> when the value equals no candidate; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="values" /> is null.</exception>
    public static bool IsNotIn<T>(this T value, params T[] values) =>
        !value.IsIn(values);

    /// <summary>
    ///     Attempts to cast the object to the specified type.
    /// </summary>
    /// <typeparam name="T">The target type.</typeparam>
    /// <param name="value">The object to cast.</param>
    /// <returns>The cast value when compatible; otherwise, the default value.</returns>
    public static T? As<T>(this object? value) =>
        value is T typed ? typed : default;

    /// <summary>
    ///     Converts the object to a string or returns an empty string when it is null.
    /// </summary>
    /// <param name="value">The object to convert.</param>
    /// <returns>The string representation or an empty string.</returns>
    public static string ToNullString(this object? value) =>
        value?.ToString() ?? string.Empty;

    /// <summary>
    ///     Executes an action when the object is null.
    /// </summary>
    /// <param name="value">The object to inspect.</param>
    /// <param name="action">The action to execute.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    public static void IfNull(this object? value, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (value is null)
            action();
    }

    /// <summary>
    ///     Selects a value when the object is null or returns a fallback value.
    /// </summary>
    /// <typeparam name="T">The reference type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="value">The object to inspect.</param>
    /// <param name="selector">The selection function executed for null.</param>
    /// <param name="fallback">The value returned when the object is not null.</param>
    /// <returns>The selected value or <paramref name="fallback" />.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector" /> is null.</exception>
    public static TResult IfNull<T, TResult>(
        this T? value,
        Func<TResult> selector,
        TResult fallback
    ) where T : class
    {
        ArgumentNullException.ThrowIfNull(selector);

        return value is null ? selector() : fallback;
    }

    /// <summary>
    ///     Creates an array containing the single value.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value to wrap.</param>
    /// <returns>An array containing the value.</returns>
    public static T[] ToSingleArray<T>(this T value) =>
        [value];
}