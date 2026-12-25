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

using System.Reflection;
using System.Text;
using System.Text.Json.Serialization.Metadata;
using Carcass.Core;

namespace Carcass.OpenApi.Conventions;

/// <summary>
///     Applies Carcass schema naming conventions to native OpenAPI documents.
/// </summary>
public static class OpenApiSchemaConventions
{
    /// <summary>
    ///     Creates a deterministic schema reference ID for a JSON type.
    /// </summary>
    /// <param name="typeInfo">The JSON type metadata.</param>
    /// <returns>The schema reference ID.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="typeInfo" /> is null.</exception>
    public static string? CreateSchemaReferenceId(JsonTypeInfo typeInfo)
    {
        ArgumentVerifier.NotNull(typeInfo, nameof(typeInfo));

        return GetSchemaReferenceId(typeInfo.Type);
    }

    /// <summary>
    ///     Gets a deterministic schema reference ID for a CLR type.
    /// </summary>
    /// <param name="type">The CLR type.</param>
    /// <returns>The schema reference ID.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="type" /> is null.</exception>
    public static string GetSchemaReferenceId(Type type)
    {
        ArgumentVerifier.NotNull(type, nameof(type));

        Type actualType = Nullable.GetUnderlyingType(type) ?? type;
        if (actualType.IsArray)
            return $"{GetSchemaReferenceId(actualType.GetElementType()!)}Array";

        if (!actualType.IsGenericType)
            return Sanitize(actualType.Name);

        Type genericDefinition = actualType.GetGenericTypeDefinition();
        Type[] arguments = actualType.GetGenericArguments();
        if (genericDefinition == typeof(Result<>))
            return $"ResultOf{GetSchemaReferenceId(arguments[0])}";

        string baseName = genericDefinition.Name.Split('`')[0];
        if (baseName is "PagedResult" or "PageResult" or "PagedList" or "Page")
            return $"PagedResultOf{GetSchemaReferenceId(arguments[0])}";

        IEnumerable<string> argumentNames = arguments.Select(GetSchemaReferenceId);
        return $"{Sanitize(baseName)}Of{string.Join("And", argumentNames)}";
    }

    /// <summary>
    ///     Determines whether the type is a strongly typed identifier.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns><c>true</c> when the type looks like a strongly typed identifier.</returns>
    public static bool IsStronglyTypedId(Type type)
    {
        ArgumentVerifier.NotNull(type, nameof(type));

        Type actualType = Nullable.GetUnderlyingType(type) ?? type;
        if (actualType.IsPrimitive || actualType == typeof(string) || actualType.IsEnum)
            return false;
        if (!actualType.Name.EndsWith("Id", StringComparison.Ordinal))
            return false;

        PropertyInfo[] properties = actualType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        return properties.Length == 1 &&
               properties[0].Name.Equals("Value", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Gets the schema ID for a type without replacing existing IDs.
    /// </summary>
    /// <param name="type">The type to name.</param>
    /// <returns>The sanitized type name.</returns>
    public static string GetTypeDisplayName(Type type)
    {
        ArgumentVerifier.NotNull(type, nameof(type));

        if (type.IsArray)
            return $"{GetTypeDisplayName(type.GetElementType()!)}[]";

        if (!type.IsGenericType)
            return type.Name;

        string baseName = type.Name.Split('`')[0];
        StringBuilder builder = new(baseName);
        builder.Append('<');
        builder.Append(string.Join(", ", type.GetGenericArguments().Select(GetTypeDisplayName)));
        builder.Append('>');
        return builder.ToString();
    }

    private static string Sanitize(string value)
    {
        StringBuilder builder = new(value.Length);
        foreach (char character in value)
        {
            if (char.IsLetterOrDigit(character) || character == '_')
                builder.Append(character);
        }

        return builder.ToString();
    }
}