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

using System.Diagnostics.CodeAnalysis;

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Serialization.Abstracts;

/// <summary>
///     Provides serialization and deserialization operations for a data format.
/// </summary>
public interface ISerializationProvider
{
    /// <summary>
    ///     Attempts to deserialize data into an object of the specified type.
    ///     Returns default when deserialization fails.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="data">The serialized data to deserialize.</param>
    /// <returns>An instance of the specified type if deserialization succeeds; otherwise, default.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="data" /> parameter is null.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    T? TryDeserialize<T>(string data);

    /// <summary>
    ///     Attempts to deserialize data into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="data">The serialized data to deserialize.</param>
    /// <param name="value">The deserialized value when successful.</param>
    /// <returns><c>true</c> if deserialization succeeded; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="data" /> parameter is null.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    bool TryDeserialize<T>(string data, [MaybeNullWhen(false)] out T value);

    /// <summary>
    ///     Attempts to deserialize data into an object of the specified type.
    /// </summary>
    /// <param name="data">The serialized data to deserialize.</param>
    /// <param name="type">The target type to deserialize into.</param>
    /// <returns>The deserialized object if successful, or null if deserialization fails.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="data" /> or <paramref name="type" /> is null.
    /// </exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    object? TryDeserialize(string data, Type type);

    /// <summary>
    ///     Attempts to deserialize data into an object of the specified type.
    /// </summary>
    /// <param name="data">The serialized data to deserialize.</param>
    /// <param name="type">The target type to deserialize into.</param>
    /// <param name="value">The deserialized value when successful.</param>
    /// <returns><c>true</c> if deserialization succeeded; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="data" /> or <paramref name="type" /> is null.
    /// </exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    bool TryDeserialize(string data, Type type, out object? value);

    /// <summary>
    ///     Deserializes data into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="data">The serialized data to deserialize.</param>
    /// <returns>An object of type <typeparamref name="T" /> created from the data.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="data" /> parameter is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if the data is invalid or results in null.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    T Deserialize<T>(string data);

    /// <summary>
    ///     Deserializes data into an object of the specified type.
    /// </summary>
    /// <param name="data">The serialized data to deserialize. Must not be null or empty.</param>
    /// <param name="type">The target type into which the data is deserialized. Must not be null.</param>
    /// <returns>An object of the specified type represented by the data.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when either <paramref name="data" /> or <paramref name="type" /> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the data cannot be deserialized or results in a null object.
    /// </exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    object Deserialize(string data, Type type);

    /// <summary>
    ///     Serializes the specified object into a string representation.
    /// </summary>
    /// <typeparam name="T">The type of the object to serialize.</typeparam>
    /// <param name="data">The object to serialize. Cannot be null.</param>
    /// <returns>A serialized string representation of the specified object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the provided object is null.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    string Serialize<T>(T data);

    /// <summary>
    ///     Asynchronously attempts to deserialize data from a readable stream.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="stream">The readable stream containing serialized data.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The deserialized value, or default when deserialization fails.</returns>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    Task<T?> TryDeserializeAsync<T>(Stream stream, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Asynchronously serializes an object to a writable stream.
    /// </summary>
    /// <typeparam name="T">The type of the object to serialize.</typeparam>
    /// <param name="data">The object to serialize.</param>
    /// <param name="destination">The writable destination stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    Task SerializeAsync<T>(T data, Stream destination, CancellationToken cancellationToken = default);
}