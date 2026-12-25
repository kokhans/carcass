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
using Carcass.Http.Options;
using Microsoft.AspNetCore.Http;

namespace Carcass.Http.Middlewares;

/// <summary>
///     Adds standard security response headers.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly CarcassHttpOptions _options;

    /// <summary>
    ///     Creates the security headers middleware.
    /// </summary>
    /// <param name="next">The next middleware.</param>
    /// <param name="options">The HTTP pipeline options.</param>
    public SecurityHeadersMiddleware(RequestDelegate next, CarcassHttpOptions options)
    {
        ArgumentVerifier.NotNull(next, nameof(next));
        ArgumentVerifier.NotNull(options, nameof(options));

        _next = next;
        _options = options;
    }

    /// <summary>
    ///     Adds security headers and invokes the next middleware.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task representing the middleware execution.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        ArgumentVerifier.NotNull(context, nameof(context));

        if (!_options.EnableSecurityHeaders)
            return _next(context);

        SetHeader(context, "X-Content-Type-Options", _options.ContentTypeOptionsHeaderValue);
        SetHeader(context, "X-Frame-Options", _options.FrameOptionsHeaderValue);
        SetHeader(context, "Referrer-Policy", _options.ReferrerPolicyHeaderValue);
        SetHeader(context, "Content-Security-Policy", _options.ContentSecurityPolicyHeaderValue);
        SetHeader(context, "Permissions-Policy", _options.PermissionsPolicyHeaderValue);
        if (context.Request.IsHttps && _options.EnableStrictTransportSecurity && _options.StrictTransportSecurityMaxAgeSeconds > 0)
            SetHeader(
                context,
                "Strict-Transport-Security",
                $"max-age={_options.StrictTransportSecurityMaxAgeSeconds}; includeSubDomains"
            );

        return _next(context);
    }

    private static void SetHeader(HttpContext context, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !context.Response.Headers.ContainsKey(name))
            context.Response.Headers[name] = value;
    }
}