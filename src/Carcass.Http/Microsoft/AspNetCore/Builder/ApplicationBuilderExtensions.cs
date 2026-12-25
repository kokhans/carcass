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
using Carcass.Http.Middlewares;
using Carcass.Http.Options;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.AspNetCore.Builder;

/// <summary>
///     Configures the Carcass HTTP middleware pipeline.
/// </summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>
    ///     Adds the Carcass HTTP middleware pipeline.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The same application builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="app" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when Carcass HTTP services are not registered.</exception>
    public static IApplicationBuilder UseCarcassHttp(this IApplicationBuilder app)
    {
        ArgumentVerifier.NotNull(app, nameof(app));

        CarcassHttpOptions options = app.ApplicationServices.GetRequiredService<CarcassHttpOptions>();
        if (options.ForwardedHeaders != ForwardedHeaders.None)
            app.UseForwardedHeaders(new ForwardedHeadersOptions {ForwardedHeaders = options.ForwardedHeaders});
        if (options.EnableResponseCompression)
            app.UseResponseCompression();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseMiddleware<HttpTelemetryMiddleware>();
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        if (options.EnableRateLimiting)
            app.UseRateLimiter();
        if (options.EnableOutputCache)
            app.UseOutputCache();

        return app;
    }

    /// <summary>
    ///     Maps the configured health check endpoint.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>The same endpoint route builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoints" /> is null.</exception>
    public static IEndpointRouteBuilder MapCarcassHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        ArgumentVerifier.NotNull(endpoints, nameof(endpoints));

        CarcassHttpOptions options = endpoints.ServiceProvider.GetRequiredService<CarcassHttpOptions>();
        if (options.EnableHealthChecks)
            endpoints.MapHealthChecks(options.HealthCheckPath);

        return endpoints;
    }
}