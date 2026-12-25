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
using Carcass.Http.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Carcass.Http.Middlewares;

/// <summary>
///     Converts unhandled exceptions into problem details responses.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly CarcassHttpOptions _options;

    /// <summary>
    ///     Creates the exception handling middleware.
    /// </summary>
    /// <param name="next">The next middleware.</param>
    /// <param name="options">The HTTP pipeline options.</param>
    public ExceptionHandlingMiddleware(RequestDelegate next, CarcassHttpOptions options)
    {
        ArgumentVerifier.NotNull(next, nameof(next));
        ArgumentVerifier.NotNull(options, nameof(options));

        _next = next;
        _options = options;
    }

    /// <summary>
    ///     Invokes the next middleware and writes problem details for exceptions.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task representing the middleware execution.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentVerifier.NotNull(context, nameof(context));

        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected; avoid writing a response for an aborted request.
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
                throw;

            ILogger<ExceptionHandlingMiddleware>? logger =
                context.RequestServices.GetService<ILogger<ExceptionHandlingMiddleware>>();
            logger?.LogError(exception, "Unhandled exception while processing {Method} {Path}.",
                context.Request.Method, context.Request.Path
            );

            ProblemDetails problem = CarcassProblemDetailsFactory.FromException(
                exception,
                _options.IncludeExceptionDetails,
                context
            );
            context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(
                problem,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: CancellationToken.None
            );
        }
    }
}