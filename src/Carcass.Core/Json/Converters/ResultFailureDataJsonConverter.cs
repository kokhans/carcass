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

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Carcass.Core.Json.Converters;

/// <summary>
///     Serializes and deserializes <see cref="KeyValuePair{TKey, TValue}" /> failure data using the runtime type name.
/// </summary>
public sealed class ResultFailureDataJsonConverter : JsonConverter<KeyValuePair<Type, object>>
{
    /// <summary>
    ///     Reads failure data from JSON.
    /// </summary>
    /// <param name="reader">The UTF-8 JSON reader.</param>
    /// <param name="typeToConvert">The type being converted.</param>
    /// <param name="options">The serializer options.</param>
    /// <returns>The deserialized failure data.</returns>
    public override KeyValuePair<Type, object> Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        using JsonDocument document = JsonDocument.ParseValue(ref reader);
        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("TypeName", out JsonElement typeNameElement) ||
            typeNameElement.GetString() is not { Length: > 0 } typeName)
            throw new JsonException("Failure data must contain a TypeName property.");

        Type type = Type.GetType(typeName, throwOnError: false)
                    ?? throw new JsonException($"Unable to resolve failure data type '{typeName}'.");

        if (!root.TryGetProperty("Data", out JsonElement dataElement))
            return new KeyValuePair<Type, object>(type, null!);

        object? data = dataElement.Deserialize(type, options);

        return new KeyValuePair<Type, object>(type, data!);
    }

    /// <summary>
    ///     Writes failure data to JSON.
    /// </summary>
    /// <param name="writer">The UTF-8 JSON writer.</param>
    /// <param name="value">The failure data to serialize.</param>
    /// <param name="options">The serializer options.</param>
    public override void Write(
        Utf8JsonWriter writer,
        KeyValuePair<Type, object> value,
        JsonSerializerOptions options
    )
    {
        writer.WriteStartObject();
        writer.WriteString("TypeName", value.Key.AssemblyQualifiedName ?? value.Key.FullName);
        writer.WritePropertyName("Data");
        JsonSerializer.Serialize(writer, value.Value, value.Key, options);
        writer.WriteEndObject();
    }
}