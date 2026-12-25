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

using System.Text;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for inspecting exceptions.
/// </summary>
public static class ExceptionExtensions
{
    /// <summary>
    ///     Gets the message of the innermost exception in the exception chain.
    /// </summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns>The message of the base exception.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception" /> is null.</exception>
    public static string GetBaseMessage(this Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception.GetBaseException().Message;
    }

    /// <summary>
    ///     Determines whether the exception or its base exception represents cancellation.
    /// </summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns><c>true</c> when the exception represents cancellation; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception" /> is null.</exception>
    public static bool IsCancellation(this Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception.GetBaseException() is OperationCanceledException;
    }

    /// <summary>
    ///     Returns the innermost exception in the exception chain.
    /// </summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns>The innermost exception.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception" /> is null.</exception>
    public static Exception GetInnermostException(this Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        Exception current = exception;
        while (current.InnerException is not null)
            current = current.InnerException;

        return current;
    }

    /// <summary>
    ///     Returns all messages in the exception chain from outermost to innermost.
    /// </summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns>The messages in the exception chain.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception" /> is null.</exception>
    public static IReadOnlyList<string> GetAllMessages(this Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        List<string> messages = [];
        Exception? current = exception;
        while (current is not null)
        {
            messages.Add(current.Message);
            current = current.InnerException;
        }

        return messages.AsReadOnly();
    }

    /// <summary>
    ///     Determines whether the exception chain contains an exception of the specified type.
    /// </summary>
    /// <typeparam name="TException">The exception type to find.</typeparam>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns><c>true</c> when the chain contains the type; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception" /> is null.</exception>
    public static bool HasInnerException<TException>(this Exception exception) where TException : Exception
    {
        ArgumentNullException.ThrowIfNull(exception);

        Exception? current = exception;
        while (current is not null)
        {
            if (current is TException)
                return true;

            current = current.InnerException;
        }

        return false;
    }

    /// <summary>
    ///     Builds a detailed log string for the exception and its inner exceptions.
    /// </summary>
    /// <param name="exception">The exception to format.</param>
    /// <returns>The formatted exception details.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception" /> is null.</exception>
    public static string ToLogString(this Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        StringBuilder builder = new();
        Exception? current = exception;
        int depth = 0;
        while (current is not null)
        {
            if (depth > 0)
                builder.AppendLine();

            if (depth > 0)
                builder.Append("InnerException: ");

            builder
                .Append(current.GetType().FullName)
                .Append(": ")
                .Append(current.Message);

            if (!string.IsNullOrWhiteSpace(current.StackTrace))
                builder.AppendLine().Append(current.StackTrace);

            current = current.InnerException;
            depth++;
        }

        return builder.ToString();
    }
}