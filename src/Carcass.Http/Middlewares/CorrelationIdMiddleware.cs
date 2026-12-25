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
///     Ensures every request has a correlation identifier and exposes it through the response header.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    /// <summary>
    ///     The default correlation header name.
    /// </summary>
    public const string DefaultHeaderName = "X-Correlation-Id";

    /// <summary>
    ///     The HTTP context item key used to store the correlation identifier.
    /// </summary>
    public const string HttpContextItemKey = "Carcass.Http.CorrelationId";

    private readonly RequestDelegate _next;
    private readonly CarcassHttpOptions _options;

    /// <summary>
    ///     Creates the correlation identifier middleware.
    /// </summary>
    /// <param name="next">The next middleware.</param>
    /// <param name="options">The HTTP pipeline options.</param>
    public CorrelationIdMiddleware(RequestDelegate next, CarcassHttpOptions options)
    {
        ArgumentVerifier.NotNull(next, nameof(next));
        ArgumentVerifier.NotNull(options, nameof(options));

        _next = next;
        _options = options;
    }

    /// <summary>
    ///     Sets or generates the correlation identifier and invokes the next middleware.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task representing the middleware execution.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentVerifier.NotNull(context, nameof(context));

        string? correlationId = TryGetIncomingCorrelationId(context);
        if (string.IsNullOrWhiteSpace(correlationId) && _options.GenerateCorrelationIdWhenMissing)
            correlationId = Guid.NewGuid().ToString("N");

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            context.Items[HttpContextItemKey] = correlationId;
            context.Response.Headers[_options.CorrelationHeaderName] = correlationId;
            context.Response.OnStarting(() =>
                {
                    context.Response.Headers[_options.CorrelationHeaderName] = correlationId;
                    return Task.CompletedTask;
                }
            );
        }

        await _next(context);
    }

    private string? TryGetIncomingCorrelationId(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue(_options.CorrelationHeaderName, out var values))
            return null;

        string candidate = values.ToString().Trim();
        if (string.IsNullOrWhiteSpace(candidate) || candidate.Length > _options.MaxCorrelationIdLength)
            return null;
        if (candidate.Any(character => char.IsControl(character)))
            return null;

        return candidate;
    }
}