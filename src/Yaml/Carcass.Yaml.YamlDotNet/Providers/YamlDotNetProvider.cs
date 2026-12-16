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
using System.Text;
using Carcass.Core;
using Carcass.Yaml.YamlDotNet.Providers.Abstracts;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

// ReSharper disable ReturnTypeCanBeNotNullable

namespace Carcass.Yaml.YamlDotNet.Providers;

/// <summary>
///     Provides functionality for YAML serialization and deserialization using the YamlDotNet library.
///     Implements the <see cref="IYamlDotNetProvider" /> interface.
/// </summary>
public sealed class YamlDotNetProvider : IYamlDotNetProvider
{
    private readonly IDeserializer _deserializer;
    private readonly ISerializer _serializer;

    /// <summary>
    ///     Provides functionality for serializing and deserializing YAML data using the YamlDotNet library.
    /// </summary>
    public YamlDotNetProvider(ISerializer serializer, IDeserializer deserializer)
    {
        ArgumentVerifier.NotNull(serializer, nameof(serializer));
        ArgumentVerifier.NotNull(deserializer, nameof(deserializer));

        _serializer = serializer;
        _deserializer = deserializer;
    }

    /// <summary>
    ///     Attempts to deserialize a YAML string into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="yaml">The YAML string to deserialize.</param>
    /// <returns>The deserialized value, or default when deserialization fails.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="yaml" /> is null.</exception>
    public T? TryDeserialize<T>(string yaml)
    {
        ArgumentVerifier.NotNull(yaml, nameof(yaml));

        return TryDeserialize<T>(yaml, out T? value) ? value : default;
    }

    /// <summary>
    ///     Attempts to deserialize a YAML string into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of the object to deserialize.</typeparam>
    /// <param name="yaml">The YAML string to deserialize.</param>
    /// <param name="value">The deserialized value when successful.</param>
    /// <returns><c>true</c> if deserialization succeeded; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="yaml" /> is null.</exception>
    public bool TryDeserialize<T>(string yaml, [MaybeNullWhen(false)] out T value)
    {
        ArgumentVerifier.NotNull(yaml, nameof(yaml));

        try
        {
            T? result = _deserializer.Deserialize<T>(yaml);
            if (result is null)
            {
                value = default!;
                return false;
            }

            value = result;
            return true;
        }
        catch (YamlException)
        {
            value = default!;
            return false;
        }
    }

    /// <summary>
    ///     Attempts to deserialize a YAML string into an object of the specified type.
    /// </summary>
    /// <param name="yaml">The YAML string to deserialize.</param>
    /// <param name="type">The target type for deserialization.</param>
    /// <returns>The deserialized object if successful; otherwise, null.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="yaml" /> or <paramref name="type" /> is null.
    /// </exception>
    public object? TryDeserialize(string yaml, Type type)
    {
        ArgumentVerifier.NotNull(yaml, nameof(yaml));
        ArgumentVerifier.NotNull(type, nameof(type));

        return TryDeserialize(yaml, type, out object? value) ? value : null;
    }

    /// <summary>
    ///     Attempts to deserialize a YAML string into an object of the specified type.
    /// </summary>
    /// <param name="yaml">The YAML string to deserialize.</param>
    /// <param name="type">The target type for deserialization.</param>
    /// <param name="value">The deserialized value when successful.</param>
    /// <returns><c>true</c> if deserialization succeeded; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="yaml" /> or <paramref name="type" /> is null.
    /// </exception>
    public bool TryDeserialize(string yaml, Type type, out object? value)
    {
        ArgumentVerifier.NotNull(yaml, nameof(yaml));
        ArgumentVerifier.NotNull(type, nameof(type));

        try
        {
            value = _deserializer.Deserialize(yaml, type);
            return value is not null;
        }
        catch (YamlException)
        {
            value = null;
            return false;
        }
    }

    /// <summary>
    ///     Deserializes a YAML string into an object of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of object to deserialize into.</typeparam>
    /// <param name="yaml">The YAML string to deserialize.</param>
    /// <returns>The deserialized object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="yaml" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when deserialization yields a null object.</exception>
    public T Deserialize<T>(string yaml)
    {
        ArgumentVerifier.NotNull(yaml, nameof(yaml));

        return TryDeserialize<T>(yaml) ?? throw new InvalidOperationException("Data is null.");
    }

    /// <summary>
    ///     Deserializes a YAML string into an object of the specified type.
    /// </summary>
    /// <param name="yaml">The YAML string to deserialize.</param>
    /// <param name="type">The target type to deserialize into.</param>
    /// <returns>The deserialized object.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="yaml" /> or <paramref name="type" /> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when deserialization produces a null object.</exception>
    public object Deserialize(string yaml, Type type)
    {
        ArgumentVerifier.NotNull(yaml, nameof(yaml));
        ArgumentVerifier.NotNull(type, nameof(type));

        if (!TryDeserialize(yaml, type, out object? value) || value is null)
            throw new InvalidOperationException("Data is null.");

        return value;
    }

    /// <summary>
    ///     Serializes an object into a YAML string.
    /// </summary>
    /// <typeparam name="T">The type of the object to serialize.</typeparam>
    /// <param name="data">The object to serialize.</param>
    /// <returns>The YAML representation of the object.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data" /> is null.</exception>
    public string Serialize<T>(T data)
    {
        if (data is null)
            throw new ArgumentNullException(nameof(data));

        return _serializer.Serialize(data);
    }

    /// <summary>
    ///     Asynchronously attempts to deserialize YAML from a readable stream.
    /// </summary>
    /// <typeparam name="T">The type to deserialize into.</typeparam>
    /// <param name="stream">The readable stream containing YAML.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The deserialized value, or default when deserialization fails.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream" /> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="stream" /> is not readable.</exception>
    public async Task<T?> TryDeserializeAsync<T>(
        Stream stream,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentVerifier.NotNull(stream, nameof(stream));
        if (!stream.CanRead)
            throw new ArgumentException("The stream must be readable.", nameof(stream));

        using StreamReader reader = new(
            stream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 1024,
            leaveOpen: true
        );
        string yaml = await reader.ReadToEndAsync(cancellationToken);

        return TryDeserialize<T>(yaml);
    }

    /// <summary>
    ///     Asynchronously serializes an object as YAML to a writable stream.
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
    public async Task SerializeAsync<T>(
        T data,
        Stream destination,
        CancellationToken cancellationToken = default
    )
    {
        if (data is null)
            throw new ArgumentNullException(nameof(data));
        ArgumentVerifier.NotNull(destination, nameof(destination));
        if (!destination.CanWrite)
            throw new ArgumentException("The destination stream must be writable.", nameof(destination));

        string yaml = _serializer.Serialize(data);
        using StreamWriter writer = new(
            destination,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            bufferSize: 1024,
            leaveOpen: true
        );
        await writer.WriteAsync(yaml.AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
    }
}
