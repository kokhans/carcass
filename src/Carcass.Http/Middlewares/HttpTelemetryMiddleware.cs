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

using System.Diagnostics;
using Carcass.Core;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Http.Options;
using Carcass.Http.Telemetry;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Carcass.Http.Middlewares;

/// <summary>
///     Enriches the current activity with HTTP and Carcass semantic attributes.
/// </summary>
public sealed class HttpTelemetryMiddleware
{
    private readonly RequestDelegate _next;
    private readonly CarcassHttpOptions _options;

    /// <summary>
    ///     Creates the telemetry middleware.
    /// </summary>
    /// <param name="next">The next middleware.</param>
    /// <param name="options">The HTTP pipeline options.</param>
    public HttpTelemetryMiddleware(RequestDelegate next, CarcassHttpOptions options)
    {
        ArgumentVerifier.NotNull(next);
        ArgumentVerifier.NotNull(options);

        _next = next;
        _options = options;
    }

    /// <summary>
    ///     Sets telemetry tags and invokes the next middleware.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task representing the middleware execution.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentVerifier.NotNull(context);

        if (!_options.EnableTelemetry)
        {
            await _next(context);
            return;
        }

        Activity? ownActivity = Activity.Current is null
            ? CarcassHttpTelemetry.ActivitySource.StartActivity("http.request")
            : null;
        using IDisposable? activityScope = ownActivity;
        Activity? activity = ownActivity ?? Activity.Current;
        if (activity is not null)
        {
            activity.SetTag(CarcassHttpTelemetry.HttpRequestMethod, context.Request.Method);
            activity.SetTag(CarcassHttpTelemetry.UrlPath, context.Request.Path.Value);
            activity.SetTag(CarcassHttpTelemetry.UrlScheme, context.Request.Scheme);
            SetContextTags(activity, context);
        }

        long started = Stopwatch.GetTimestamp();
        try
        {
            await _next(context);
        }
        finally
        {
            int statusCode = context.Response.StatusCode;
            activity?.SetTag(CarcassHttpTelemetry.HttpResponseStatusCode, statusCode);
            KeyValuePair<string, object?>[] tags =
            [
                new(CarcassHttpTelemetry.HttpRequestMethod, context.Request.Method),
                new(CarcassHttpTelemetry.HttpResponseStatusCode, statusCode)
            ];
            CarcassHttpTelemetry.Requests.Add(1, tags);
            CarcassHttpTelemetry.RequestDuration.Record(
                Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                tags
            );
        }
    }

    private static void SetContextTags(Activity activity, HttpContext context)
    {
        IServiceProvider services = context.RequestServices;
        string? correlationId = services.GetService<ICorrelationIdAccessor>()?.TryGetCorrelationId();
        string? tenantId = services.GetService<ITenantIdAccessor>()?.TryGetTenantId();
        string? userId = services.GetService<IUserIdAccessor>()?.TryGetUserId();
        if (!string.IsNullOrWhiteSpace(correlationId))
            activity.SetTag(CarcassHttpTelemetry.CorrelationId, correlationId);
        if (!string.IsNullOrWhiteSpace(tenantId))
            activity.SetTag(CarcassHttpTelemetry.TenantId, tenantId);
        if (!string.IsNullOrWhiteSpace(userId))
            activity.SetTag(CarcassHttpTelemetry.UserId, userId);
    }
}