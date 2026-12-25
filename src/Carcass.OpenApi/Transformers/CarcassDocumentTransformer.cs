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

using Carcass.OpenApi.Options;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Carcass.OpenApi.Transformers;

internal sealed class CarcassDocumentTransformer(
    CarcassOpenApiOptions options,
    CarcassOpenApiDocumentOptions documentOptions
) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        document.Info ??= new OpenApiInfo();
        document.Info.Title = documentOptions.Title;
        document.Info.Version = documentOptions.Version;
        document.Info.Description = documentOptions.Description ?? options.Description;

        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        if (options.IncludeFailureResponses)
        {
            document.Components.Schemas.TryAdd(
                "ValidationProblemDetails",
                ProblemDetailsSchemaFactory.CreateValidationProblemSchema()
            );
            document.Components.Schemas.TryAdd(
                "DomainProblemDetails",
                ProblemDetailsSchemaFactory.CreateDomainProblemSchema()
            );
        }

        if (options.IncludeBearerSecurity)
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[options.BearerSchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Bearer authentication."
            };
            document.Security ??= [];
            document.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(options.BearerSchemeName, document)] = []
            }
            );
        }

        return Task.CompletedTask;
    }
}