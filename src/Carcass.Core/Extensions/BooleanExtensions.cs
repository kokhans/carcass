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
///     Provides extension methods for Boolean values.
/// </summary>
public static class BooleanExtensions
{
    /// <summary>
    ///     Executes an action when the value is true.
    /// </summary>
    /// <param name="value">The Boolean value to inspect.</param>
    /// <param name="action">The action to execute.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    public static void IfTrue(this bool value, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (value)
            action();
    }

    /// <summary>
    ///     Executes an action when the value is false.
    /// </summary>
    /// <param name="value">The Boolean value to inspect.</param>
    /// <param name="action">The action to execute.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action" /> is null.</exception>
    public static void IfFalse(this bool value, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (!value)
            action();
    }

    /// <summary>
    ///     Executes one of two actions depending on the Boolean value.
    /// </summary>
    /// <param name="value">The Boolean value to inspect.</param>
    /// <param name="ifTrue">The action executed when true.</param>
    /// <param name="ifFalse">The action executed when false.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="ifTrue" /> or <paramref name="ifFalse" /> is null.
    /// </exception>
    public static void IfTrueElse(this bool value, Action ifTrue, Action ifFalse)
    {
        ArgumentNullException.ThrowIfNull(ifTrue);
        ArgumentNullException.ThrowIfNull(ifFalse);

        if (value)
            ifTrue();
        else
            ifFalse();
    }

    /// <summary>
    ///     Converts the Boolean value to yes or no text.
    /// </summary>
    /// <param name="value">The Boolean value to convert.</param>
    /// <param name="trueText">The text returned when true.</param>
    /// <param name="falseText">The text returned when false.</param>
    /// <returns><paramref name="trueText" /> when true; otherwise, <paramref name="falseText" />.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="trueText" /> or <paramref name="falseText" /> is null.
    /// </exception>
    public static string ToYesNo(this bool value, string trueText = "Yes", string falseText = "No")
    {
        ArgumentNullException.ThrowIfNull(trueText);
        ArgumentNullException.ThrowIfNull(falseText);

        return value ? trueText : falseText;
    }

    /// <summary>
    ///     Converts the Boolean value to an integer.
    /// </summary>
    /// <param name="value">The Boolean value to convert.</param>
    /// <returns>One when true; otherwise, zero.</returns>
    public static int ToInt32(this bool value) =>
        value ? 1 : 0;

    /// <summary>
    ///     Returns the opposite Boolean value.
    /// </summary>
    /// <param name="value">The Boolean value to invert.</param>
    /// <returns>The inverted Boolean value.</returns>
    public static bool Toggle(this bool value) =>
        !value;
}