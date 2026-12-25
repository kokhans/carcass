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
using Carcass.Http.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Carcass.Http.Results;

/// <summary>
///     Converts Carcass results to HTTP results.
/// </summary>
public static class ResultHttpExtensions
{
    /// <summary>
    ///     Converts a Carcass result to an HTTP result.
    /// </summary>
    /// <typeparam name="T">The payload type.</typeparam>
    /// <param name="result">The result to convert.</param>
    /// <returns>An HTTP result that writes the payload or problem details.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="result" /> is null.</exception>
    public static IResult ToHttpResult<T>(this Result<T> result)
    {
        ArgumentVerifier.NotNull(result, nameof(result));

        return new ResultHttpResult<T>(result);
    }

    private sealed class ResultHttpResult<T>(Result<T> result) : IResult
    {
        public async Task ExecuteAsync(HttpContext httpContext)
        {
            ArgumentVerifier.NotNull(httpContext, nameof(httpContext));

            if (result.IsSuccess)
            {
                httpContext.Response.StatusCode = StatusCodes.Status200OK;
                await httpContext.Response.WriteAsJsonAsync(result.Payload, httpContext.RequestAborted);
                return;
            }

            ProblemDetails problem = CarcassProblemDetailsFactory.FromResult(result, false, httpContext)
                                     ?? CarcassProblemDetailsFactory.FromException(
                                         new InvalidOperationException("Result failure.")
                                     );
            httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(
                problem,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: httpContext.RequestAborted
            );
        }
    }
}