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
}