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

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using Carcass.Core;
using Carcass.Core.Exceptions;
using Carcass.Http.Middlewares;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Carcass.Http.Errors;

/// <summary>
///     Creates deterministic problem details for exceptions, validation failures, and result failures.
/// </summary>
public static class CarcassProblemDetailsFactory
{
    /// <summary>
    ///     Creates problem details for an exception.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <param name="includeExceptionDetails">Whether exception messages are included.</param>
    /// <param name="httpContext">The optional HTTP context.</param>
    /// <returns>The problem details.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception" /> is null.</exception>
    public static ProblemDetails FromException(
        Exception exception,
        bool includeExceptionDetails = false,
        HttpContext? httpContext = null
    )
    {
        ArgumentVerifier.NotNull(exception);

        if (exception is ValidationException validationException)
        {
            ProblemDetails validationProblem = FromValidationResults(
                [validationException.ValidationResult],
                includeExceptionDetails ? validationException.Message : "Validation failed.",
                httpContext
            );
            Decorate(validationProblem, validationException, includeExceptionDetails, httpContext);
            return validationProblem;
        }

        if (exception is DomainException domainException)
        {
            int domainStatus = MapStatusCode(domainException);
            ProblemDetails domainProblem = new()
            {
                Status = domainStatus,
                Title = GetTitle(domainStatus),
                Type = $"https://httpstatuses.io/{domainStatus}",
                Detail = domainException.Message
            };
            domainProblem.Extensions["code"] = domainException.Code;
            if (domainException.Errors is { Count: > 0 })
                domainProblem.Extensions["errors"] = domainException.Errors;
            Decorate(domainProblem, domainException, includeExceptionDetails, httpContext);
            return domainProblem;
        }

        int status = MapStatusCode(exception);
        ProblemDetails problem = new()
        {
            Status = status,
            Title = GetTitle(status),
            Type = $"https://httpstatuses.io/{status}",
            Detail = includeExceptionDetails ? exception.Message : null
        };
        Decorate(problem, exception, includeExceptionDetails, httpContext);
        return problem;
    }

    /// <summary>
    ///     Creates problem details for validation results.
    /// </summary>
    /// <param name="results">The validation results.</param>
    /// <param name="title">The optional problem title.</param>
    /// <param name="httpContext">The optional HTTP context.</param>
    /// <returns>The problem details.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="results" /> is null.</exception>
    public static ProblemDetails FromValidationResults(
        IEnumerable<ValidationResult> results,
        string? title = null,
        HttpContext? httpContext = null
    )
    {
        ArgumentVerifier.NotNull(results);

        Dictionary<string, string[]> errors = results
            .SelectMany(result =>
                (result.MemberNames.Any() ? result.MemberNames : ["request"]).Select(member =>
                    new KeyValuePair<string, string>(member, result.ErrorMessage ?? "Invalid value.")
                )
            )
            .GroupBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Select(pair => pair.Value).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.OrdinalIgnoreCase
            );
        if (errors.Count == 0)
            errors["request"] = ["Invalid value."];

        ProblemDetails problem = new()
        {
            Status = StatusCodes.Status400BadRequest,
            Title = title ?? "Validation failed.",
            Type = $"https://httpstatuses.io/{StatusCodes.Status400BadRequest}"
        };
        problem.Extensions["errors"] = errors;
        Decorate(problem, null, false, httpContext);
        return problem;
    }

    /// <summary>
    ///     Creates problem details for a failed result, or returns null for a successful result.
    /// </summary>
    /// <typeparam name="T">The result payload type.</typeparam>
    /// <param name="result">The result.</param>
    /// <param name="includeExceptionDetails">Whether exception messages are included.</param>
    /// <param name="httpContext">The optional HTTP context.</param>
    /// <returns>The problem details, or null when the result is successful.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="result" /> is null.</exception>
    public static ProblemDetails? FromResult<T>(
        Result<T> result,
        bool includeExceptionDetails = false,
        HttpContext? httpContext = null
    )
    {
        ArgumentVerifier.NotNull(result);

        if (result.IsSuccess)
            return null;

        int status = result.FailureException is not null
            ? MapStatusCode(result.FailureException)
            : StatusCodes.Status400BadRequest;
        ProblemDetails problem = new()
        {
            Status = status,
            Title = GetTitle(status),
            Type = $"https://httpstatuses.io/{status}",
            Detail = result.FailureReason
        };
        Decorate(problem, result.FailureException, includeExceptionDetails, httpContext);
        return problem;
    }

    /// <summary>
    ///     Maps an exception to a deterministic HTTP status code.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns>The HTTP status code.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="exception" /> is null.</exception>
    public static int MapStatusCode(Exception exception)
    {
        ArgumentVerifier.NotNull(exception);

        return exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            DomainException domainException => domainException.Kind switch
            {
                DomainFailureKind.Validation => StatusCodes.Status400BadRequest,
                DomainFailureKind.NotFound => StatusCodes.Status404NotFound,
                DomainFailureKind.Conflict => StatusCodes.Status409Conflict,
                DomainFailureKind.Forbidden => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status422UnprocessableEntity
            },
            ArgumentException => StatusCodes.Status400BadRequest,
            UnauthorizedAccessException => StatusCodes.Status403Forbidden,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            FileNotFoundException => StatusCodes.Status404NotFound,
            OperationCanceledException => StatusCodes.Status408RequestTimeout,
            TimeoutException => StatusCodes.Status408RequestTimeout,
            NotImplementedException => StatusCodes.Status501NotImplemented,
            _ => StatusCodes.Status500InternalServerError
        };
    }

    /// <summary>
    ///     Gets the standard problem title for a status code.
    /// </summary>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <returns>The problem title.</returns>
    public static string GetTitle(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Bad Request",
        StatusCodes.Status403Forbidden => "Forbidden",
        StatusCodes.Status404NotFound => "Not Found",
        StatusCodes.Status408RequestTimeout => "Request Timeout",
        StatusCodes.Status409Conflict => "Conflict",
        StatusCodes.Status422UnprocessableEntity => "Unprocessable Entity",
        StatusCodes.Status501NotImplemented => "Not Implemented",
        _ => "Internal Server Error"
    };

    private static void Decorate(
        ProblemDetails problem,
        Exception? exception,
        bool includeExceptionDetails,
        HttpContext? httpContext
    )
    {
        string? traceId = Activity.Current?.Id ?? httpContext?.TraceIdentifier;
        if (!string.IsNullOrWhiteSpace(traceId))
            problem.Extensions["traceId"] = traceId;
        if (httpContext?.Items.TryGetValue(CorrelationIdMiddleware.HttpContextItemKey, out object? correlationId) == true &&
            correlationId is string correlationIdValue)
            problem.Extensions["correlationId"] = correlationIdValue;
        if (exception is not null && includeExceptionDetails)
            problem.Extensions["exceptionType"] = exception.GetType().FullName;
    }
}