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

using System.Globalization;
using System.Reflection;
using Carcass.OpenApi.Options;
using Carcass.OpenApi.Xml;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Carcass.OpenApi.Transformers;

internal sealed class CarcassOperationTransformer(
    CarcassOpenApiOptions options,
    XmlDocumentationCatalog xmlDocumentation
) : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        AddHeaderParameters(operation);
        AddFailureResponses(operation);

        MethodInfo? method = GetMethod(context.Description);
        ApplyXmlDocumentation(operation, method);
        ApplyObsoleteMapping(operation, method);
        ApplyResponseMediaTypes(operation, context.Description);

        return Task.CompletedTask;
    }

    private void AddHeaderParameters(OpenApiOperation operation)
    {
        operation.Parameters ??= [];
        if (options.IncludeTenantHeader)
            AddHeaderParameter(operation, options.TenantHeaderName, "Tenant identifier.");
        if (options.IncludeCorrelationHeader)
            AddHeaderParameter(operation, options.CorrelationHeaderName, "Request correlation identifier.");
    }

    private void AddFailureResponses(OpenApiOperation operation)
    {
        if (!options.IncludeFailureResponses)
            return;

        operation.Responses ??= new OpenApiResponses();
        AddFailureResponse(
            operation,
            "400",
            "Validation failed.",
            ProblemDetailsSchemaFactory.CreateValidationProblemSchema(),
            ProblemDetailsSchemaFactory.CreateValidationExample()
        );
        AddFailureResponse(
            operation,
            "409",
            "Domain conflict.",
            ProblemDetailsSchemaFactory.CreateDomainProblemSchema(),
            ProblemDetailsSchemaFactory.CreateDomainExample(
                "https://httpstatuses.io/409",
                "Conflict",
                StatusCodes.Status409Conflict,
                "domain.conflict",
                "The domain state conflicts with the request."
            )
        );
        AddFailureResponse(
            operation,
            "422",
            "Domain rule violation.",
            ProblemDetailsSchemaFactory.CreateDomainProblemSchema(),
            ProblemDetailsSchemaFactory.CreateDomainExample(
                "https://httpstatuses.io/422",
                "Unprocessable Entity",
                StatusCodes.Status422UnprocessableEntity,
                "domain.rule-violation",
                "The request violates a domain rule."
            )
        );
    }

    private static void AddFailureResponse(
        OpenApiOperation operation,
        string statusCode,
        string description,
        OpenApiSchema schema,
        System.Text.Json.Nodes.JsonObject example
    )
    {
        if (operation.Responses is null || operation.Responses.ContainsKey(statusCode))
            return;

        operation.Responses[statusCode] = ProblemDetailsSchemaFactory.CreateProblemResponse(
            description,
            schema,
            example
        );
    }

    private static void AddHeaderParameter(OpenApiOperation operation, string name, string description)
    {
        if (operation.Parameters is not { } parameters)
            return;

        if (parameters.Any(parameter =>
                string.Equals(parameter.Name, name, StringComparison.OrdinalIgnoreCase) &&
                parameter.In == ParameterLocation.Header
            ))
            return;

        parameters.Add(new OpenApiParameter
        {
            Name = name,
            In = ParameterLocation.Header,
            Required = false,
            Description = description,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        }
        );
    }

    private void ApplyXmlDocumentation(OpenApiOperation operation, MethodInfo? method)
    {
        if (!xmlDocumentation.TryGetMethod(method, out XmlDocumentationEntry documentation))
            return;

        if (!string.IsNullOrWhiteSpace(documentation.Summary))
            operation.Summary ??= documentation.Summary;
        if (!string.IsNullOrWhiteSpace(documentation.Remarks))
            operation.Description ??= documentation.Remarks;

        if (operation.Parameters is not null)
        {
            foreach (IOpenApiParameter parameter in operation.Parameters)
            {
                if (parameter.Name is not null &&
                    documentation.Parameters.TryGetValue(parameter.Name, out string? description))
                    parameter.Description ??= description;
            }
        }

        if (operation.Responses is not null)
        {
            foreach (KeyValuePair<string, IOpenApiResponse> response in operation.Responses)
            {
                if (documentation.Responses.TryGetValue(response.Key, out string? description))
                    response.Value.Description ??= description;
            }
        }
    }

    private static void ApplyObsoleteMapping(OpenApiOperation operation, MethodInfo? method)
    {
        if (method?.GetCustomAttribute<ObsoleteAttribute>() is not null ||
            method?.DeclaringType?.GetCustomAttribute<ObsoleteAttribute>() is not null)
            operation.Deprecated = true;
    }

    private static void ApplyResponseMediaTypes(OpenApiOperation operation, ApiDescription description)
    {
        foreach (ApiResponseType responseType in description.SupportedResponseTypes)
        {
            string? mediaType = GetMediaType(responseType.Type);
            if (mediaType is null)
                continue;

            string statusCode = responseType.StatusCode.ToString(CultureInfo.InvariantCulture);
            if (operation.Responses is null || !operation.Responses.TryGetValue(statusCode, out IOpenApiResponse? existing))
            {
                existing = new OpenApiResponse { Description = "Response." };
                if (operation.Responses is not null)
                    operation.Responses[statusCode] = existing;
            }

            if (existing is not OpenApiResponse response)
                continue;

            IDictionary<string, IOpenApiMediaType> content = response.Content ?? new Dictionary<string, IOpenApiMediaType>();
            if (!content.ContainsKey(mediaType))
                content[mediaType] = new OpenApiMediaType();
            response.Content = content;
        }
    }

    private static string? GetMediaType(Type? type)
    {
        if (type is null)
            return null;

        if (type == typeof(Stream) || type == typeof(byte[]))
            return "application/octet-stream";

        if (type.IsGenericType &&
            type.GetGenericTypeDefinition() == typeof(IAsyncEnumerable<>))
            return "text/event-stream";

        return null;
    }

    private static MethodInfo? GetMethod(ApiDescription description)
    {
        if (description.ActionDescriptor is ControllerActionDescriptor controllerAction)
            return controllerAction.MethodInfo;

        return description.ActionDescriptor.EndpointMetadata.OfType<MethodInfo>().FirstOrDefault();
    }
}