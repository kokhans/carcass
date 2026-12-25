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
// ReSharper disable MemberCanBePrivate.Global

using System.Text.Json.Serialization;
using Carcass.Core.Json.Converters;

namespace Carcass.Core;

/// <summary>
///     Represents a shortened, URL-safe version of a globally unique identifier (GUID).
///     Provides methods for encoding and decoding between standard GUIDs and short, string-based representations.
/// </summary>
[JsonConverter(typeof(ShortGuidJsonConverter))]
public readonly struct ShortGuid : IEquatable<ShortGuid>
{
    /// <summary>
    ///     Represents a predefined, empty instance of the <see cref="ShortGuid" /> type.
    /// </summary>
    public static readonly ShortGuid Empty = new(Guid.Empty);

    private readonly Guid _guid;
    private readonly string? _value;

    /// <summary>
    ///     Initializes a <see cref="ShortGuid" /> from its encoded string representation.
    /// </summary>
    /// <param name="value">The encoded ShortGuid string.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value" /> is null or whitespace.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="value" /> is not a valid ShortGuid.</exception>
    public ShortGuid(string value)
    {
        ArgumentVerifier.NotNull(value, nameof(value));

        _guid = Decode(value);
        _value = Encode(_guid);
    }

    /// <summary>
    ///     Initializes a <see cref="ShortGuid" /> from a <see cref="Guid" />.
    /// </summary>
    /// <param name="guid">The GUID to encode.</param>
    public ShortGuid(Guid guid)
    {
        _guid = guid;
        _value = Encode(guid);
    }

    /// <summary>
    ///     Gets the underlying <see cref="Guid" /> value.
    /// </summary>
    public Guid Guid => _guid;

    /// <summary>
    ///     Gets the canonical encoded string representation of the GUID.
    /// </summary>
    public string Value => _value ?? Encode(_guid);

    /// <summary>
    ///     Returns the canonical encoded string representation of the ShortGuid.
    /// </summary>
    /// <returns>The encoded ShortGuid value.</returns>
    public override string ToString() => Value;

    /// <summary>
    ///     Determines whether the current instance is equal to the specified object.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns><c>true</c> if equal; otherwise, <c>false</c>.</returns>
    public override bool Equals(object? obj) => obj switch
    {
        ShortGuid shortGuid => Equals(shortGuid),
        Guid guid => _guid.Equals(guid),
        string value => TryParse(value, out ShortGuid parsed) && Equals(parsed),
        _ => false
    };

    /// <summary>
    ///     Computes the hash code for the current ShortGuid instance.
    /// </summary>
    /// <returns>The hash code derived from the underlying GUID.</returns>
    public override int GetHashCode() => _guid.GetHashCode();

    /// <summary>
    ///     Generates a new <see cref="ShortGuid" /> using a new GUID.
    /// </summary>
    /// <returns>A new <see cref="ShortGuid" /> wrapping a newly generated GUID.</returns>
    public static ShortGuid NewGuid() => new(Guid.NewGuid());

    /// <summary>
    ///     Encodes a GUID string into a ShortGuid string.
    /// </summary>
    /// <param name="value">The GUID string to encode.</param>
    /// <returns>The encoded ShortGuid string.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="value" /> is null or whitespace.</exception>
    /// <exception cref="FormatException">Thrown if <paramref name="value" /> is not a valid GUID.</exception>
    public static string Encode(string value)
    {
        ArgumentVerifier.NotNull(value, nameof(value));

        Guid guid = Guid.Parse(value);

        return Encode(guid);
    }

    /// <summary>
    ///     Encodes a <see cref="Guid" /> into a shortened string representation.
    /// </summary>
    /// <param name="guid">The <see cref="Guid" /> to encode.</param>
    /// <returns>The encoded ShortGuid string.</returns>
    public static string Encode(Guid guid)
    {
        string encoded = Convert.ToBase64String(guid.ToByteArray());
        encoded = encoded
            .Replace("/", "_")
            .Replace("+", "-");

        return encoded[..22];
    }

    /// <summary>
    ///     Decodes a ShortGuid string into its <see cref="Guid" /> equivalent.
    /// </summary>
    /// <param name="value">The encoded ShortGuid string.</param>
    /// <returns>The decoded <see cref="Guid" />.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="value" /> is null or whitespace.</exception>
    /// <exception cref="FormatException">Thrown if <paramref name="value" /> is not a valid ShortGuid.</exception>
    public static Guid Decode(string value)
    {
        ArgumentVerifier.NotNull(value, nameof(value));

        if (value.Length != 22)
            throw new FormatException("A ShortGuid value must be exactly 22 characters long.");

        string normalized = value
            .Replace("_", "/")
            .Replace("-", "+");

        byte[] buffer;
        try
        {
            buffer = Convert.FromBase64String(normalized + "==");
        }
        catch (FormatException exception)
        {
            throw new FormatException("The provided value is not a valid ShortGuid.", exception);
        }

        if (buffer.Length != 16)
            throw new FormatException("The provided value is not a valid ShortGuid.");

        return new Guid(buffer);
    }

    /// <summary>
    ///     Attempts to parse an encoded ShortGuid string.
    /// </summary>
    /// <param name="value">The encoded ShortGuid string.</param>
    /// <param name="shortGuid">The parsed ShortGuid when successful.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public static bool TryParse(string? value, out ShortGuid shortGuid)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            shortGuid = default;
            return false;
        }

        try
        {
            shortGuid = new ShortGuid(value);
            return true;
        }
        catch (FormatException)
        {
            shortGuid = default;
            return false;
        }
    }

    /// <summary>
    ///     Determines whether two ShortGuid values are equal.
    /// </summary>
    /// <param name="lhs">The left-hand value.</param>
    /// <param name="rhs">The right-hand value.</param>
    /// <returns><c>true</c> if both values represent the same GUID; otherwise, <c>false</c>.</returns>
    public static bool operator ==(ShortGuid lhs, ShortGuid rhs) => lhs._guid == rhs._guid;

    /// <summary>
    ///     Determines whether two ShortGuid values are not equal.
    /// </summary>
    /// <param name="lhs">The left-hand value.</param>
    /// <param name="rhs">The right-hand value.</param>
    /// <returns><c>true</c> if values represent different GUIDs; otherwise, <c>false</c>.</returns>
    public static bool operator !=(ShortGuid lhs, ShortGuid rhs) => !(lhs == rhs);

    /// <summary>
    ///     Converts a ShortGuid to its encoded string representation.
    /// </summary>
    /// <param name="shortGuid">The ShortGuid to convert.</param>
    public static implicit operator string(ShortGuid shortGuid) => shortGuid.Value;

    /// <summary>
    ///     Converts a ShortGuid to its underlying GUID.
    /// </summary>
    /// <param name="shortGuid">The ShortGuid to convert.</param>
    public static implicit operator Guid(ShortGuid shortGuid) => shortGuid._guid;

    /// <summary>
    ///     Converts an encoded string to a ShortGuid.
    /// </summary>
    /// <param name="value">The encoded ShortGuid string.</param>
    public static implicit operator ShortGuid(string value) => new(value);

    /// <summary>
    ///     Converts a GUID to a ShortGuid.
    /// </summary>
    /// <param name="guid">The GUID to convert.</param>
    public static implicit operator ShortGuid(Guid guid) => new(guid);

    /// <summary>
    ///     Determines whether the current ShortGuid instance equals another ShortGuid instance.
    /// </summary>
    /// <param name="other">The ShortGuid instance to compare.</param>
    /// <returns><c>true</c> if both represent the same GUID; otherwise, <c>false</c>.</returns>
    public bool Equals(ShortGuid other) => _guid.Equals(other._guid);
}