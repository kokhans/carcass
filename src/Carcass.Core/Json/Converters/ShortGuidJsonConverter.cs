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
///     Converts <see cref="ShortGuid" /> values to and from JSON strings.
/// </summary>
public sealed class ShortGuidJsonConverter : JsonConverter<ShortGuid>
{
    /// <summary>
    ///     Reads a <see cref="ShortGuid" /> from a JSON string.
    /// </summary>
    /// <param name="reader">The UTF-8 JSON reader.</param>
    /// <param name="typeToConvert">The type being converted.</param>
    /// <param name="options">The serializer options.</param>
    /// <returns>The parsed <see cref="ShortGuid" />.</returns>
    /// <exception cref="JsonException">Thrown when the JSON token is not a valid ShortGuid string.</exception>
    public override ShortGuid Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("ShortGuid value must be a JSON string.");

        string? value = reader.GetString();
        if (!ShortGuid.TryParse(value, out ShortGuid shortGuid))
            throw new JsonException($"'{value}' is not a valid ShortGuid value.");

        return shortGuid;
    }

    /// <summary>
    ///     Writes a <see cref="ShortGuid" /> as a JSON string.
    /// </summary>
    /// <param name="writer">The UTF-8 JSON writer.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="options">The serializer options.</param>
    public override void Write(
        Utf8JsonWriter writer,
        ShortGuid value,
        JsonSerializerOptions options
    ) => writer.WriteStringValue(value.Value);
}