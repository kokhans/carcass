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

using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace Carcass.OpenApi.Transformers;

internal static class ProblemDetailsSchemaFactory
{
    internal static OpenApiSchema CreateValidationProblemSchema() =>
        CreateProblemSchema("Validation failure problem details.", includeErrors: true, includeCode: false);

    internal static OpenApiSchema CreateDomainProblemSchema() =>
        CreateProblemSchema("Domain failure problem details.", includeErrors: false, includeCode: true);

    internal static JsonObject CreateValidationExample() => new()
    {
        ["type"] = "https://httpstatuses.io/400",
        ["title"] = "Bad Request",
        ["status"] = 400,
        ["detail"] = "Validation failed.",
        ["traceId"] = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00",
        ["correlationId"] = "correlation-1",
        ["errors"] = new JsonObject
        {
            ["name"] = new JsonArray(JsonValue.Create("Name is required."))
        }
    };

    internal static JsonObject CreateDomainExample(string type, string title, int status, string code, string detail) => new()
    {
        ["type"] = type,
        ["title"] = title,
        ["status"] = status,
        ["detail"] = detail,
        ["code"] = code,
        ["traceId"] = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00",
        ["correlationId"] = "correlation-1"
    };

    internal static OpenApiResponse CreateProblemResponse(
        string description,
        OpenApiSchema schema,
        JsonObject example
    ) => new()
    {
        Description = description,
        Content = new Dictionary<string, IOpenApiMediaType>
        {
            ["application/problem+json"] = new OpenApiMediaType
            {
                Schema = schema,
                Example = example
            }
        }
    };

    private static OpenApiSchema CreateProblemSchema(string description, bool includeErrors, bool includeCode)
    {
        Dictionary<string, IOpenApiSchema> properties = new()
        {
            ["type"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["title"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
            ["detail"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["traceId"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["correlationId"] = new OpenApiSchema { Type = JsonSchemaType.String }
        };
        if (includeCode)
            properties["code"] = new OpenApiSchema { Type = JsonSchemaType.String };
        if (includeErrors)
        {
            properties["errors"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                AdditionalProperties = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Items = new OpenApiSchema { Type = JsonSchemaType.String }
                }
            };
        }

        return new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Description = description,
            Properties = properties,
            Required = new HashSet<string> { "type", "title", "status" }
        };
    }
}