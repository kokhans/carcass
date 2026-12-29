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

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Carcass.OpenApi.Options;

/// <summary>
///     Configures native .NET 11 OpenAPI document generation.
/// </summary>
public sealed class CarcassOpenApiOptions
{
    /// <summary>
    ///     Gets the configuration section name.
    /// </summary>
    public const string SectionName = "Carcass:OpenApi";

    /// <summary>
    ///     Gets or sets the default document name.
    /// </summary>
    public string DocumentName { get; set; } = "v1";

    /// <summary>
    ///     Gets or sets the default document title.
    /// </summary>
    public string Title { get; set; } = "Carcass API";

    /// <summary>
    ///     Gets or sets the default document version.
    /// </summary>
    public string Version { get; set; } = "v1";

    /// <summary>
    ///     Gets or sets the optional default document description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    ///     Gets or sets the route prefix used for document JSON endpoints.
    /// </summary>
    public string RoutePrefix { get; set; } = "/openapi";

    /// <summary>
    ///     Gets or sets a value indicating whether XML documentation files are loaded.
    /// </summary>
    public bool IncludeXmlDocumentation { get; set; } = true;

    /// <summary>
    ///     Gets or sets explicit XML documentation files. When empty, XML files in the application directory are scanned.
    /// </summary>
    public List<string> XmlDocumentationFiles { get; set; } = [];

    /// <summary>
    ///     Gets or sets a value indicating whether a Bearer security scheme is added.
    /// </summary>
    public bool IncludeBearerSecurity { get; set; } = true;

    /// <summary>
    ///     Gets or sets the Bearer security scheme name.
    /// </summary>
    public string BearerSchemeName { get; set; } = "Bearer";

    /// <summary>
    ///     Gets or sets a value indicating whether the tenant header parameter is added to operations.
    /// </summary>
    public bool IncludeTenantHeader { get; set; } = true;

    /// <summary>
    ///     Gets or sets the tenant header name.
    /// </summary>
    public string TenantHeaderName { get; set; } = "X-Tenant-Id";

    /// <summary>
    ///     Gets or sets a value indicating whether the correlation header parameter is added to operations.
    /// </summary>
    public bool IncludeCorrelationHeader { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether validation and domain failure responses are added to operations.
    /// </summary>
    public bool IncludeFailureResponses { get; set; } = true;

    /// <summary>
    ///     Gets or sets the correlation header name.
    /// </summary>
    public string CorrelationHeaderName { get; set; } = "X-Correlation-Id";

    /// <summary>
    ///     Gets or sets the versioned documents to generate. When empty, one document is generated from the default values.
    /// </summary>
    public List<CarcassOpenApiDocumentOptions> Documents { get; set; } = [];

    /// <summary>
    ///     Gets or sets the lightweight UI options.
    /// </summary>
    public CarcassOpenApiUiOptions Ui { get; set; } = new();

    /// <summary>
    ///     Gets document transformer hooks applied after the built-in transformers.
    /// </summary>
    public List<Func<OpenApiDocument, OpenApiDocumentTransformerContext, CancellationToken, Task>>
        DocumentTransformers { get; } = [];

    /// <summary>
    ///     Gets operation transformer hooks applied after the built-in transformers.
    /// </summary>
    public List<Func<OpenApiOperation, OpenApiOperationTransformerContext, CancellationToken, Task>>
        OperationTransformers { get; } = [];

    /// <summary>
    ///     Gets schema transformer hooks applied after the built-in transformers.
    /// </summary>
    public List<Func<OpenApiSchema, OpenApiSchemaTransformerContext, CancellationToken, Task>>
        SchemaTransformers { get; } = [];
}