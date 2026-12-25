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

using Carcass.Core;
using Carcass.OpenApi.Conventions;
using Carcass.OpenApi.Options;
using Carcass.OpenApi.Transformers;
using Carcass.OpenApi.Xml;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Registers native ASP.NET Core OpenAPI services for Carcass applications.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Adds Carcass OpenAPI services configured from the "Carcass:OpenApi" configuration section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">An optional options configuration callback.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> or <paramref name="configuration" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when options are invalid.</exception>
    public static IServiceCollection AddCarcassOpenApi(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<CarcassOpenApiOptions>? configure = null
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));
        ArgumentVerifier.NotNull(configuration, nameof(configuration));

        CarcassOpenApiOptions options = new();
        configuration.GetSection(CarcassOpenApiOptions.SectionName).Bind(options);
        configure?.Invoke(options);

        return AddCarcassOpenApiCore(services, options);
    }

    /// <summary>
    ///     Adds Carcass OpenAPI services configured by code.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">An optional options configuration callback.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when options are invalid.</exception>
    public static IServiceCollection AddCarcassOpenApi(
        this IServiceCollection services,
        Action<CarcassOpenApiOptions>? configure = null
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        CarcassOpenApiOptions options = new();
        configure?.Invoke(options);

        return AddCarcassOpenApiCore(services, options);
    }

    private static IServiceCollection AddCarcassOpenApiCore(
        IServiceCollection services,
        CarcassOpenApiOptions options
    )
    {
        CarcassOpenApiOptionsValidator.ValidateOrThrow(options);

        services.AddSingleton(options);
        services.AddSingleton<IOptions<CarcassOpenApiOptions>>(Microsoft.Extensions.Options.Options.Create(options));
        services.TryAddSingleton<IValidateOptions<CarcassOpenApiOptions>, CarcassOpenApiOptionsValidator>();

        XmlDocumentationCatalog xmlDocumentation = XmlDocumentationCatalog.Load(options);
        foreach (CarcassOpenApiDocumentOptions document in ResolveDocuments(options))
        {
            CarcassOpenApiDocumentOptions currentDocument = document;
            services.AddOpenApi(
                currentDocument.Name,
                nativeOptions => ConfigureNativeOptions(
                    nativeOptions,
                    options,
                    currentDocument,
                    xmlDocumentation
                )
            );
        }

        return services;
    }

    private static List<CarcassOpenApiDocumentOptions> ResolveDocuments(CarcassOpenApiOptions options) =>
        options.Documents.Count > 0
            ? options.Documents
            :
            [
                new CarcassOpenApiDocumentOptions
                {
                    Name = options.DocumentName,
                    Title = options.Title,
                    Version = options.Version,
                    Description = options.Description
                }
            ];

    private static void ConfigureNativeOptions(
        OpenApiOptions nativeOptions,
        CarcassOpenApiOptions options,
        CarcassOpenApiDocumentOptions document,
        XmlDocumentationCatalog xmlDocumentation
    )
    {
        nativeOptions.OpenApiVersion = OpenApiSpecVersion.OpenApi3_2;
        nativeOptions.CreateSchemaReferenceId = OpenApiSchemaConventions.CreateSchemaReferenceId;
        nativeOptions.AddDocumentTransformer(new CarcassDocumentTransformer(options, document));
        nativeOptions.AddOperationTransformer(new CarcassOperationTransformer(options, xmlDocumentation));
        nativeOptions.AddSchemaTransformer(new CarcassSchemaTransformer());

        foreach (Func<OpenApiDocument, OpenApiDocumentTransformerContext, CancellationToken, Task> transformer in options.DocumentTransformers)
            nativeOptions.AddDocumentTransformer((documentModel, context, cancellationToken) =>
                transformer(documentModel, context, cancellationToken)
            );
        foreach (Func<OpenApiOperation, OpenApiOperationTransformerContext, CancellationToken, Task> transformer in options.OperationTransformers)
            nativeOptions.AddOperationTransformer((operation, context, cancellationToken) =>
                transformer(operation, context, cancellationToken)
            );
        foreach (Func<OpenApiSchema, OpenApiSchemaTransformerContext, CancellationToken, Task> transformer in options.SchemaTransformers)
            nativeOptions.AddSchemaTransformer((schema, context, cancellationToken) =>
                transformer(schema, context, cancellationToken)
            );
    }
}