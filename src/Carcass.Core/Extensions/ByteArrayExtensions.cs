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
///     Provides extension methods for byte arrays.
/// </summary>
public static class ByteArrayExtensions
{
    /// <summary>
    ///     Converts the byte array to a lowercase hexadecimal string.
    /// </summary>
    /// <param name="bytes">The bytes to convert.</param>
    /// <returns>The hexadecimal string, or <c>null</c> when <paramref name="bytes" /> is null.</returns>
    public static string? ToHexString(this byte[]? bytes) =>
        bytes is null ? null : Convert.ToHexString(bytes).ToLowerInvariant();

    /// <summary>
    ///     Converts the byte array to a Base64 string.
    /// </summary>
    /// <param name="bytes">The bytes to convert.</param>
    /// <returns>The Base64 string, or <c>null</c> when <paramref name="bytes" /> is null.</returns>
    public static string? ToBase64String(this byte[]? bytes) =>
        bytes is null ? null : Convert.ToBase64String(bytes);

    /// <summary>
    ///     Decodes a Base64 string into bytes.
    /// </summary>
    /// <param name="value">The Base64 string to decode.</param>
    /// <returns>The decoded bytes, or <c>null</c> when <paramref name="value" /> is null.</returns>
    /// <exception cref="FormatException">Thrown when the input is not a valid Base64 string.</exception>
    public static byte[]? Base64ToBytes(this string? value) =>
        value is null ? null : Convert.FromBase64String(value);

    /// <summary>
    ///     Creates a read-only memory stream from the byte array.
    /// </summary>
    /// <param name="bytes">The bytes to wrap.</param>
    /// <returns>The memory stream, or <c>null</c> when <paramref name="bytes" /> is null.</returns>
    public static MemoryStream? ToMemoryStream(this byte[]? bytes) =>
        bytes is null ? null : new MemoryStream(bytes, writable: false);

    /// <summary>
    ///     Decodes the byte array as UTF-8 text.
    /// </summary>
    /// <param name="bytes">The bytes to decode.</param>
    /// <returns>The decoded string, or <c>null</c> when <paramref name="bytes" /> is null.</returns>
    public static string? ToUtf8String(this byte[]? bytes) =>
        bytes is null ? null : Encoding.UTF8.GetString(bytes);

    /// <summary>
    ///     Concatenates two byte arrays.
    /// </summary>
    /// <param name="first">The first byte array.</param>
    /// <param name="second">The second byte array.</param>
    /// <returns>A new byte array containing both inputs.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="first" /> or <paramref name="second" /> is null.
    /// </exception>
    public static byte[] Combine(this byte[] first, byte[] second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        byte[] result = new byte[checked(first.Length + second.Length)];
        Buffer.BlockCopy(first, 0, result, 0, first.Length);
        Buffer.BlockCopy(second, 0, result, first.Length, second.Length);
        return result;
    }

    /// <summary>
    ///     Copies a slice of the byte array.
    /// </summary>
    /// <param name="source">The source byte array.</param>
    /// <param name="offset">The zero-based start offset.</param>
    /// <param name="length">The number of bytes to copy.</param>
    /// <returns>A new byte array containing the slice.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="offset" /> or <paramref name="length" /> is outside the source bounds.
    /// </exception>
    public static byte[] CopySlice(this byte[] source, int offset, int length)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        if (offset > source.Length || length > source.Length - offset)
            throw new ArgumentOutOfRangeException(nameof(length), length, "The slice exceeds the source length.");

        byte[] result = new byte[length];
        Buffer.BlockCopy(source, offset, result, 0, length);
        return result;
    }
}