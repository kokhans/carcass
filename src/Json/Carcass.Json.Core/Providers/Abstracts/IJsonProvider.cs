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

namespace Carcass.Json.Core.Providers.Abstracts;

/// <summary>
///     Provides functionality for serializing and deserializing JSON data.
/// </summary>
public interface IJsonProvider
{
    /// <summary>
    ///     Attempts to deserialize a JSON string into an object of the specified type.
    ///     Returns default when deserialization fails or the JSON is invalid.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="json">The JSON string to deserialize.</param>
    /// <returns>An instance of the specified type if deserialization succeeds; otherwise, default.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="json" /> parameter is null.</exception>
    T? TryDeserialize<T>(string json);

    /// <summary>
    ///     Attempts to deserialize a JSON string into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="json">The JSON string to deserialize.</param>
    /// <param name="value">The deserialized value when successful.</param>
    /// <returns><c>true</c> if deserialization succeeded; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="json" /> parameter is null.</exception>
    bool TryDeserialize<T>(string json, [MaybeNullWhen(false)] out T value);

    /// <summary>
    ///     Tries to deserialize a JSON string into an object of the specified type.
    /// </summary>
    /// <param name="json">The JSON string to deserialize.</param>
    /// <param name="type">The target type to deserialize into.</param>
    /// <returns>The deserialized object if successful, or null if deserialization fails.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="json" /> or <paramref name="type" /> is null.
    /// </exception>
    object? TryDeserialize(string json, Type type);

    /// <summary>
    ///     Attempts to deserialize a JSON string into an object of the specified type.
    /// </summary>
    /// <param name="json">The JSON string to deserialize.</param>
    /// <param name="type">The target type to deserialize into.</param>
    /// <param name="value">The deserialized value when successful.</param>
    /// <returns><c>true</c> if deserialization succeeded; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="json" /> or <paramref name="type" /> is null.
    /// </exception>
    bool TryDeserialize(string json, Type type, out object? value);

    /// <summary>
    ///     Deserializes a JSON string into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="json">The JSON string to deserialize.</param>
    /// <returns>An object of type <typeparamref name="T" /> created from the JSON string.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="json" /> parameter is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if the JSON string is invalid or results in null.</exception>
    T Deserialize<T>(string json);

    /// <summary>
    ///     Deserializes a JSON string into an object of a specified type.
    /// </summary>
    /// <param name="json">The JSON string to deserialize. Must not be null or empty.</param>
    /// <param name="type">The target type into which the JSON string is deserialized. Must not be null.</param>
    /// <returns>An object of the specified type represented by the JSON string.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when either <paramref name="json" /> or <paramref name="type" /> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the JSON cannot be deserialized or results in a null object.
    /// </exception>
    object Deserialize(string json, Type type);

    /// <summary>
    ///     Serializes the specified object into its JSON string representation.
    /// </summary>
    /// <typeparam name="T">The type of the object to serialize.</typeparam>
    /// <param name="data">The object to serialize. Cannot be null.</param>
    /// <returns>A JSON string representation of the specified object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the provided object is null.</exception>
    string Serialize<T>(T data);

    /// <summary>
    ///     Asynchronously attempts to deserialize JSON from a readable stream.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="stream">The readable stream containing JSON.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The deserialized value, or default when deserialization fails.</returns>
    Task<T?> TryDeserializeAsync<T>(Stream stream, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Asynchronously serializes an object as JSON to a writable stream.
    /// </summary>
    /// <typeparam name="T">The type of the object to serialize.</typeparam>
    /// <param name="data">The object to serialize.</param>
    /// <param name="destination">The writable destination stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SerializeAsync<T>(T data, Stream destination, CancellationToken cancellationToken = default);
}