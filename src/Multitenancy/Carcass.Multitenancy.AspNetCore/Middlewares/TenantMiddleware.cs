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
using Carcass.Multitenancy.AspNetCore.Features;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Exceptions;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.Providers.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Carcass.Multitenancy.AspNetCore.Middlewares;

/// <summary>
///     Middleware that handles multitenancy by resolving the current tenant
///     and injecting it into the HTTP context.
/// </summary>
/// <typeparam name="TTenant">
///     The type representing the tenant, which must implement <see cref="ITenant" />.
/// </typeparam>
public sealed class TenantMiddleware<TTenant> where TTenant : class, ITenant
{
    /// <summary>
    ///     Represents the next middleware in the HTTP request pipeline.
    ///     This delegate is invoked to proceed with the subsequent middleware or the terminal processing of the request.
    /// </summary>
    private readonly RequestDelegate _next;

    /// <summary>
    ///     Stores tenant resolution strictness options.
    /// </summary>
    private readonly TenantResolutionOptions _options;

    /// <summary>
    ///     Middleware responsible for tenant resolution in a multi-tenant application.
    ///     Processes incoming HTTP requests and ensures tenant-related logic is applied.
    /// </summary>
    public TenantMiddleware(RequestDelegate next) : this(next, new TenantResolutionOptions())
    {
    }

    /// <summary>
    ///     Middleware responsible for tenant resolution with explicit options.
    /// </summary>
    /// <param name="next">The next middleware in the pipeline.</param>
    /// <param name="options">The tenant resolution options.</param>
    public TenantMiddleware(RequestDelegate next, TenantResolutionOptions options)
    {
        ArgumentVerifier.NotNull(next, nameof(next));
        ArgumentVerifier.NotNull(options, nameof(options));

        _next = next;
        _options = options;
    }

    /// <summary>
    ///     Middleware to manage tenants in the application by resolving and setting the tenant information
    ///     into the current HTTP context.
    /// </summary>
    /// <param name="httpContext">The current HTTP context associated with the middleware pipeline.</param>
    /// <param name="tenantProvider">The tenant provider used to resolve the current tenant.</param>
    /// <param name="tenantScopeFactory">The factory that creates the ambient tenant scope.</param>
    /// <returns>A <see cref="Task" /> representing the completion of the middleware's processing logic.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when a required middleware dependency is null.
    /// </exception>
    public async Task InvokeAsync(
        HttpContext httpContext,
        ITenantProvider<TTenant> tenantProvider,
        ITenantScopeFactory<TTenant> tenantScopeFactory
    )
    {
        ArgumentVerifier.NotNull(httpContext, nameof(httpContext));
        ArgumentVerifier.NotNull(tenantProvider, nameof(tenantProvider));
        ArgumentVerifier.NotNull(tenantScopeFactory, nameof(tenantScopeFactory));

        TenantFeature<TTenant>? feature = httpContext.Features.Get<TenantFeature<TTenant>>();
        if (feature is null)
        {
            TTenant? resolvedTenant;
            try
            {
                resolvedTenant = await tenantProvider.GetTenantAsync(httpContext.RequestAborted);
            }
            catch (TenantResolutionException exception)
            {
                await WriteProblemAsync(
                    httpContext,
                    StatusCodes.Status400BadRequest,
                    "Tenant resolution failed",
                    exception.Message
                );
                return;
            }

            feature = new TenantFeature<TTenant> {Tenant = resolvedTenant};
            httpContext.Features.Set(feature);
        }

        if (feature.Tenant is null)
        {
            if (_options.RequireTenant)
            {
                await WriteProblemAsync(
                    httpContext,
                    StatusCodes.Status400BadRequest,
                    "Tenant is required",
                    "A tenant must be resolved for this request."
                );
                return;
            }

            await _next(httpContext);
            return;
        }

        using ITenantScope tenantScope = tenantScopeFactory.BeginScope(feature.Tenant);
        await _next(httpContext);
    }

    private static async Task WriteProblemAsync(
        HttpContext httpContext,
        int statusCode,
        string title,
        string detail
    )
    {
        if (httpContext.Response.HasStarted)
            return;

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail
            },
            httpContext.RequestAborted
        );
    }
}