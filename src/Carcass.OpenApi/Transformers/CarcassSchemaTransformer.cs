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
using Carcass.Core;
using Carcass.OpenApi.Conventions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Carcass.OpenApi.Transformers;

internal sealed class CarcassSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        Type type = context.JsonTypeInfo.Type;
        Type actualType = Nullable.GetUnderlyingType(type) ?? type;

        if (actualType.GetCustomAttribute<ObsoleteAttribute>() is not null)
            schema.Deprecated = true;

        if (actualType.IsGenericType && actualType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            schema.Description ??= "Result envelope containing either a successful payload or failure details.";
            SetPropertyDescription(schema, "Payload", "Payload produced when the operation succeeds.");
            SetPropertyDescription(schema, "FailureReason", "Human-readable failure reason.");
            SetPropertyDescription(schema, "IsSuccess", "Indicates whether the operation succeeded.");
        }
        else if (actualType == typeof(ProblemDetails) ||
                 string.Equals(actualType.FullName, "Microsoft.AspNetCore.Mvc.ProblemDetails", StringComparison.Ordinal))
        {
            schema.Description ??= "RFC 9457 problem details.";
        }
        else if (actualType == typeof(HttpValidationProblemDetails) ||
                 string.Equals(actualType.Name, "HttpValidationProblemDetails", StringComparison.Ordinal))
        {
            schema.Description ??= "RFC 9457 validation problem details.";
            SetPropertyDescription(schema, "errors", "Validation errors keyed by member name.");
        }
        else if (actualType.IsGenericType &&
                 actualType.GetGenericTypeDefinition().Name.StartsWith("PagedResult", StringComparison.Ordinal))
        {
            schema.Description ??= "Paged result collection.";
            SetPropertyDescription(schema, "Items", "Items on the current page.");
            SetPropertyDescription(schema, "Page", "Current page number.");
            SetPropertyDescription(schema, "PageSize", "Maximum number of items per page.");
            SetPropertyDescription(schema, "TotalCount", "Total number of matching items.");
        }
        else if (actualType.IsEnum)
        {
            string[] values = Enum.GetNames(actualType);
            schema.Description ??= $"Enum values: {string.Join(", ", values)}.";
        }
        else if (OpenApiSchemaConventions.IsStronglyTypedId(actualType))
        {
            schema.Title ??= actualType.Name;
            schema.Description ??= "Strongly typed identifier.";
        }

        if (context.JsonTypeInfo.PolymorphismOptions is not null)
            schema.Description ??= "Union type with configured derived types.";

        if (actualType == typeof(byte[]))
            schema.Description ??= "Base64-encoded binary payload.";
        else if (actualType == typeof(Stream))
            schema.Description ??= "Binary stream payload.";

        return Task.CompletedTask;
    }

    private static void SetPropertyDescription(OpenApiSchema schema, string propertyName, string description)
    {
        if (schema.Properties is null)
            return;

        KeyValuePair<string, IOpenApiSchema>? property = schema.Properties
            .FirstOrDefault(entry => string.Equals(entry.Key, propertyName, StringComparison.OrdinalIgnoreCase));
        if (property is { Value: OpenApiSchema propertySchema })
            propertySchema.Description ??= description;
    }
}