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
///     Provides extension methods for streams.
/// </summary>
public static class StreamExtensions
{
    /// <summary>
    ///     Reads the remaining stream content into a byte array without disposing the stream.
    /// </summary>
    /// <param name="stream">The stream to read.</param>
    /// <returns>The remaining bytes, or <c>null</c> when <paramref name="stream" /> is null.</returns>
    public static byte[]? ToByteArray(this Stream? stream)
    {
        if (stream is null)
            return null;

        using MemoryStream memoryStream = new();
        stream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }

    /// <summary>
    ///     Reads the remaining stream content as text without disposing the stream.
    /// </summary>
    /// <param name="stream">The stream to read.</param>
    /// <param name="encoding">The text encoding. Defaults to UTF-8.</param>
    /// <returns>The stream text, or <c>null</c> when <paramref name="stream" /> is null.</returns>
    public static string? ReadToEnd(this Stream? stream, Encoding? encoding = null)
    {
        if (stream is null)
            return null;

        using StreamReader reader = new(
            stream,
            encoding ?? Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1024,
            leaveOpen: true
        );

        return reader.ReadToEnd();
    }

    /// <summary>
    ///     Writes text to the stream using the specified encoding.
    /// </summary>
    /// <param name="stream">The stream to write.</param>
    /// <param name="value">The text to write.</param>
    /// <param name="encoding">The text encoding. Defaults to UTF-8.</param>
    /// <returns>The same stream instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="stream" /> or <paramref name="value" /> is null.
    /// </exception>
    public static Stream WriteString(this Stream stream, string value, Encoding? encoding = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(value);

        byte[] bytes = (encoding ?? Encoding.UTF8).GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);
        return stream;
    }

    /// <summary>
    ///     Resets the stream position to the beginning.
    /// </summary>
    /// <param name="stream">The stream to rewind.</param>
    /// <returns>The same stream instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream" /> is null.</exception>
    /// <exception cref="NotSupportedException">Thrown when the stream cannot seek.</exception>
    public static Stream Rewind(this Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanSeek)
            throw new NotSupportedException("The stream does not support seeking.");

        stream.Position = 0;
        return stream;
    }

    /// <summary>
    ///     Copies the stream content into a new memory stream without disposing the source stream.
    /// </summary>
    /// <param name="stream">The stream to copy.</param>
    /// <returns>A memory stream containing the remaining source bytes.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream" /> is null.</exception>
    public static MemoryStream ToMemoryStream(this Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        MemoryStream memoryStream = new();
        stream.CopyTo(memoryStream);
        memoryStream.Position = 0;
        return memoryStream;
    }
}