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
///     Provides extension methods for GUID values.
/// </summary>
public static class GuidExtensions
{
    /// <summary>
    ///     Determines whether the GUID is equal to <see cref="Guid.Empty" />.
    /// </summary>
    /// <param name="value">The GUID to inspect.</param>
    /// <returns><c>true</c> when the GUID is empty; otherwise, <c>false</c>.</returns>
    public static bool IsEmpty(this Guid value) =>
        value == Guid.Empty;

    /// <summary>
    ///     Determines whether the GUID is not equal to <see cref="Guid.Empty" />.
    /// </summary>
    /// <param name="value">The GUID to inspect.</param>
    /// <returns><c>true</c> when the GUID is not empty; otherwise, <c>false</c>.</returns>
    public static bool IsNotEmpty(this Guid value) =>
        value != Guid.Empty;

    /// <summary>
    ///     Converts the GUID to a Base64 string.
    /// </summary>
    /// <param name="value">The GUID to convert.</param>
    /// <returns>The Base64 representation of the GUID bytes.</returns>
    public static string ToBase64String(this Guid value) =>
        Convert.ToBase64String(value.ToByteArray());

    /// <summary>
    ///     Converts the GUID to its 32-digit hexadecimal representation without hyphens.
    /// </summary>
    /// <param name="value">The GUID to convert.</param>
    /// <returns>The GUID string without hyphens.</returns>
    public static string ToStringWithoutHyphens(this Guid value) =>
        value.ToString("N");

    /// <summary>
    ///     Converts a Base64 string to a GUID.
    /// </summary>
    /// <param name="value">The Base64 string to parse.</param>
    /// <returns>The parsed GUID, or <c>null</c> when the input is null or invalid.</returns>
    public static Guid? FromBase64Guid(this string? value)
    {
        if (value is null)
            return null;

        try
        {
            byte[] bytes = Convert.FromBase64String(value);
            return bytes.Length == 16 ? new Guid(bytes) : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}