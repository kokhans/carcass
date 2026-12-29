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
///     Provides extension methods for delegates and event handlers.
/// </summary>
public static class DelegateExtensions
{
    /// <summary>
    ///     Invokes the action when it is not null.
    /// </summary>
    /// <param name="action">The action to invoke.</param>
    public static void InvokeIfNotNull(this Action? action) =>
        action?.Invoke();

    /// <summary>
    ///     Invokes the action with an argument when it is not null.
    /// </summary>
    /// <typeparam name="T">The argument type.</typeparam>
    /// <param name="action">The action to invoke.</param>
    /// <param name="argument">The argument to pass.</param>
    public static void InvokeIfNotNull<T>(this Action<T>? action, T argument) =>
        action?.Invoke(argument);

    /// <summary>
    ///     Invokes the action with two arguments when it is not null.
    /// </summary>
    /// <typeparam name="T1">The first argument type.</typeparam>
    /// <typeparam name="T2">The second argument type.</typeparam>
    /// <param name="action">The action to invoke.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    public static void InvokeIfNotNull<T1, T2>(this Action<T1, T2>? action, T1 first, T2 second) =>
        action?.Invoke(first, second);

    /// <summary>
    ///     Invokes the function when it is not null or returns a fallback value.
    /// </summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="func">The function to invoke.</param>
    /// <param name="defaultValue">The value returned when the function is null.</param>
    /// <returns>The function result or <paramref name="defaultValue" />.</returns>
    public static TResult InvokeOrDefault<TResult>(
        this Func<TResult>? func,
        TResult defaultValue = default!
    ) =>
        func is null ? defaultValue : func();

    /// <summary>
    ///     Invokes the function with an argument when it is not null or returns a fallback value.
    /// </summary>
    /// <typeparam name="T">The argument type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="func">The function to invoke.</param>
    /// <param name="argument">The argument to pass.</param>
    /// <param name="defaultValue">The value returned when the function is null.</param>
    /// <returns>The function result or <paramref name="defaultValue" />.</returns>
    public static TResult InvokeOrDefault<T, TResult>(
        this Func<T, TResult>? func,
        T argument,
        TResult defaultValue = default!
    ) =>
        func is null ? defaultValue : func(argument);

    /// <summary>
    ///     Raises the event handler when it is not null.
    /// </summary>
    /// <param name="handler">The event handler to invoke.</param>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The event arguments.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="args" /> is null.</exception>
    public static void Raise(this EventHandler? handler, object? sender, EventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        handler?.Invoke(sender, args);
    }

    /// <summary>
    ///     Raises the generic event handler when it is not null.
    /// </summary>
    /// <typeparam name="TEventArgs">The event argument type.</typeparam>
    /// <param name="handler">The event handler to invoke.</param>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The event arguments.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="args" /> is null.</exception>
    public static void Raise<TEventArgs>(
        this EventHandler<TEventArgs>? handler,
        object? sender,
        TEventArgs args
    ) where TEventArgs : EventArgs
    {
        ArgumentNullException.ThrowIfNull(args);

        handler?.Invoke(sender, args);
    }
}