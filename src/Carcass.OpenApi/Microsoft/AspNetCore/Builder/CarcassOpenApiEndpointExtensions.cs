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

using System.Net;
using System.Text;
using Carcass.Core;
using Carcass.OpenApi.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.AspNetCore.Builder;

/// <summary>
///     Maps Carcass OpenAPI document and UI endpoints.
/// </summary>
public static class CarcassOpenApiEndpointExtensions
{
    /// <summary>
    ///     Maps the native OpenAPI JSON document endpoint for every configured document.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>The same endpoint route builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoints" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when Carcass OpenAPI services are not registered.</exception>
    public static IEndpointRouteBuilder UseCarcassOpenApi(this IEndpointRouteBuilder endpoints)
    {
        ArgumentVerifier.NotNull(endpoints, nameof(endpoints));

        CarcassOpenApiOptions options = endpoints.ServiceProvider.GetRequiredService<CarcassOpenApiOptions>();
        string routePrefix = options.RoutePrefix.TrimEnd('/');
        endpoints.MapOpenApi($"{routePrefix}/{{documentName}}.json");

        return endpoints;
    }

    /// <summary>
    ///     Maps a lightweight HTML index page that links to configured OpenAPI documents.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>The same endpoint route builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoints" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when Carcass OpenAPI services are not registered.</exception>
    public static IEndpointRouteBuilder UseCarcassOpenApiUi(this IEndpointRouteBuilder endpoints)
    {
        ArgumentVerifier.NotNull(endpoints, nameof(endpoints));

        CarcassOpenApiOptions options = endpoints.ServiceProvider.GetRequiredService<CarcassOpenApiOptions>();
        if (!options.Ui.Enabled)
            return endpoints;

        string html = BuildUiHtml(options);
        endpoints.MapGet(options.Ui.Route, () => Results.Content(html, "text/html; charset=utf-8"));

        return endpoints;
    }

    private static string BuildUiHtml(CarcassOpenApiOptions options)
    {
        string routePrefix = options.RoutePrefix.TrimEnd('/');
        IEnumerable<CarcassOpenApiDocumentOptions> documents = options.Documents.Count > 0
            ? options.Documents
            : [
                new CarcassOpenApiDocumentOptions
                {
                    Name = options.DocumentName,
                    Title = options.Title,
                    Version = options.Version
                }
            ];

        StringBuilder builder = new();
        builder.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>");
        builder.Append(WebUtility.HtmlEncode(options.Ui.Title));
        builder.Append("</title></head><body><h1>");
        builder.Append(WebUtility.HtmlEncode(options.Ui.Title));
        builder.Append("</h1><ul>");
        foreach (CarcassOpenApiDocumentOptions document in documents.Where(document => document.IncludeInUi))
        {
            string url = $"{routePrefix}/{Uri.EscapeDataString(document.Name)}.json";
            builder.Append("<li><a href=\"");
            builder.Append(WebUtility.HtmlEncode(url));
            builder.Append("\">");
            builder.Append(WebUtility.HtmlEncode($"{document.Title} ({document.Version})"));
            builder.Append("</a></li>");
        }

        builder.Append("</ul></body></html>");
        return builder.ToString();
    }
}