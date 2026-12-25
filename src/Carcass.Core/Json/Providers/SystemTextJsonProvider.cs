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
using System.Text.Json;
using Carcass.Core.Json.Providers.Abstracts;

namespace Carcass.Core.Json.Providers;

/// <summary>
///     Provides JSON serialization and deserialization operations using System.Text.Json.
/// </summary>
public sealed class SystemTextJsonProvider : ISystemTextJsonProvider
{
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>
    ///     Provides JSON serialization and deserialization operations using System.Text.Json.
    /// </summary>
    public SystemTextJsonProvider(JsonSerializerOptions jsonSerializerOptions)
    {
        ArgumentVerifier.NotNull(jsonSerializerOptions);

        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <summary>
    ///     Attempts to deserialize a JSON string into an object of the specified type.
    ///     Returns default if deserialization fails or the JSON represents a null value.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize the JSON string into.</typeparam>
    /// <param name="data">The JSON string to be deserialized.</param>
    /// <returns>The deserialized value, or default when deserialization fails.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data" /> is null.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public T? TryDeserialize<T>(string data)
    {
        ArgumentVerifier.NotNull(data);

        return TryDeserialize<T>(data, out T? value) ? value : default;
    }

    /// <summary>
    ///     Attempts to deserialize a JSON string into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="data">The JSON string to deserialize.</param>
    /// <param name="value">The deserialized value when successful.</param>
    /// <returns><c>true</c> if deserialization succeeded; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data" /> is null.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public bool TryDeserialize<T>(string data, [MaybeNullWhen(false)] out T value)
    {
        ArgumentVerifier.NotNull(data);

        try
        {
            T? result = JsonSerializer.Deserialize<T>(data, _jsonSerializerOptions);
            if (result is null)
            {
                value = default!;
                return false;
            }

            value = result;
            return true;
        }
        catch (JsonException)
        {
            value = default!;
            return false;
        }
        catch (NotSupportedException)
        {
            value = default!;
            return false;
        }
    }

    /// <summary>
    ///     Attempts to deserialize a JSON string into an object of the specified type.
    /// </summary>
    /// <param name="data">The JSON string to deserialize.</param>
    /// <param name="type">The target type to deserialize into.</param>
    /// <returns>The deserialized object if successful, or null when deserialization fails.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="data" /> or <paramref name="type" /> is null.
    /// </exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public object? TryDeserialize(string data, Type type)
    {
        ArgumentVerifier.NotNull(data);
        ArgumentVerifier.NotNull(type);

        return TryDeserialize(data, type, out object? value) ? value : null;
    }

    /// <summary>
    ///     Attempts to deserialize a JSON string into an object of the specified type.
    /// </summary>
    /// <param name="data">The JSON string to deserialize.</param>
    /// <param name="type">The target type to deserialize into.</param>
    /// <param name="value">The deserialized value when successful.</param>
    /// <returns><c>true</c> if deserialization succeeded; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="data" /> or <paramref name="type" /> is null.
    /// </exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public bool TryDeserialize(string data, Type type, out object? value)
    {
        ArgumentVerifier.NotNull(data);
        ArgumentVerifier.NotNull(type);

        try
        {
            value = JsonSerializer.Deserialize(data, type, _jsonSerializerOptions);
            return value is not null;
        }
        catch (JsonException)
        {
            value = null;
            return false;
        }
        catch (NotSupportedException)
        {
            value = null;
            return false;
        }
    }

    /// <summary>
    ///     Deserializes a JSON string into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="data">The JSON string to deserialize.</param>
    /// <returns>The deserialized object.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="data" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if deserialization yields a null object.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public T Deserialize<T>(string data)
    {
        ArgumentVerifier.NotNull(data);

        return TryDeserialize<T>(data) ?? throw new InvalidOperationException("Data is null.");
    }

    /// <summary>
    ///     Deserializes a JSON string into an object of the specified type.
    /// </summary>
    /// <param name="data">The JSON string to deserialize.</param>
    /// <param name="type">The target type to deserialize into.</param>
    /// <returns>The deserialized object.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="data" /> or <paramref name="type" /> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown if deserialization results in a null object.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public object Deserialize(string data, Type type)
    {
        ArgumentVerifier.NotNull(data);
        ArgumentVerifier.NotNull(type);

        if (!TryDeserialize(data, type, out object? value) || value is null)
            throw new InvalidOperationException("Data is null.");

        return value;
    }

    /// <summary>
    ///     Serializes an object to a JSON string using the configured serializer options.
    /// </summary>
    /// <typeparam name="T">The type of the object to serialize.</typeparam>
    /// <param name="data">The object to serialize.</param>
    /// <returns>A JSON string representing the serialized object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data" /> is null.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public string Serialize<T>(T data)
    {
        if (data is null)
            throw new ArgumentNullException(nameof(data));

        return JsonSerializer.Serialize(data, _jsonSerializerOptions);
    }

    /// <summary>
    ///     Asynchronously attempts to deserialize JSON from a readable stream.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="stream">The readable stream containing JSON.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The deserialized value, or default when deserialization fails.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream" /> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="stream" /> is not readable.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public async Task<T?> TryDeserializeAsync<T>(
        Stream stream,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentVerifier.NotNull(stream);
        if (!stream.CanRead)
            throw new ArgumentException("The stream must be readable.", nameof(stream));

        try
        {
            return await JsonSerializer.DeserializeAsync<T>(stream, _jsonSerializerOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return default;
        }
        catch (NotSupportedException)
        {
            return default;
        }
    }

    /// <summary>
    ///     Asynchronously serializes an object as JSON to a writable stream.
    /// </summary>
    /// <typeparam name="T">The type of the object to serialize.</typeparam>
    /// <param name="data">The object to serialize.</param>
    /// <param name="destination">The writable destination stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="data" /> or <paramref name="destination" /> is null.
    /// </exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="destination" /> is not writable.</exception>
    [RequiresUnreferencedCode("System.Text.Json reflection serialization is not trimming compatible.")]
    [RequiresDynamicCode("System.Text.Json reflection serialization is not compatible with Native AOT.")]
    public async Task SerializeAsync<T>(
        T data,
        Stream destination,
        CancellationToken cancellationToken = default
    )
    {
        if (data is null)
            throw new ArgumentNullException(nameof(data));
        ArgumentVerifier.NotNull(destination);
        if (!destination.CanWrite)
            throw new ArgumentException("The destination stream must be writable.", nameof(destination));

        await JsonSerializer.SerializeAsync(destination, data, _jsonSerializerOptions, cancellationToken);
    }
}