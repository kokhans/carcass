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
using Carcass.Core;
using Carcass.Http.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;

namespace Carcass.Http.Validation;

/// <summary>
///     Provides asynchronous validation helpers for minimal API endpoints.
/// </summary>
public static class ValidationEndpointExtensions
{
    /// <summary>
    ///     Validates a request for an endpoint and returns a validation problem result when invalid.
    /// </summary>
    /// <typeparam name="TRequest">The request type.</typeparam>
    /// <param name="request">The request to validate.</param>
    /// <param name="httpContext">The current HTTP context.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A validation problem result when invalid; otherwise, null.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
    public static Task<IResult?> ValidateAsync<TRequest>(
        this TRequest request,
        HttpContext httpContext,
        CancellationToken cancellationToken = default
    ) where TRequest : class
    {
        ArgumentVerifier.NotNull(httpContext);

        return ValidateAsync(request, httpContext.RequestServices, httpContext, cancellationToken);
    }

    /// <summary>
    ///     Validates a request and returns a validation problem result when invalid.
    /// </summary>
    /// <typeparam name="TRequest">The request type.</typeparam>
    /// <param name="request">The request to validate.</param>
    /// <param name="serviceProvider">The service provider containing validation services.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A validation problem result when invalid; otherwise, null.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
    public static Task<IResult?> ValidateAsync<TRequest>(
        this TRequest request,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default
    ) where TRequest : class =>
        ValidateAsync(request, serviceProvider, null, cancellationToken);

    private static async Task<IResult?> ValidateAsync<TRequest>(
        TRequest request,
        IServiceProvider? serviceProvider,
        HttpContext? httpContext,
        CancellationToken cancellationToken
    ) where TRequest : class
    {
        ArgumentVerifier.NotNull(request);

        IServiceProvider services = serviceProvider ?? httpContext?.RequestServices
                                                 ?? throw new ArgumentNullException(nameof(serviceProvider));
        IReadOnlyList<ValidationResult> results = await ValidateRequestAsync(request, services, cancellationToken);
        if (results.Count == 0)
            return null;

        Microsoft.AspNetCore.Mvc.ProblemDetails problem = CarcassProblemDetailsFactory.FromValidationResults(
            results,
            "Validation failed.",
            httpContext
        );
        return global::Microsoft.AspNetCore.Http.Results.Json(
            problem,
            statusCode: StatusCodes.Status400BadRequest,
            contentType: "application/problem+json"
        );
    }

    private static async Task<IReadOnlyList<ValidationResult>> ValidateRequestAsync<TRequest>(
        TRequest request,
        IServiceProvider services,
        CancellationToken cancellationToken
    ) where TRequest : class
    {
        ValidationOptions? validationOptions = services.GetService<ValidationOptions>()
                                               ?? services.GetService<IOptions<ValidationOptions>>()?.Value;
        if (validationOptions is not null &&
            validationOptions.TryGetValidatableTypeInfo(typeof(TRequest), out IValidatableTypeInfo? typeInfo) &&
            typeInfo is not null)
        {
            ValidateContext context = new()
            {
                ServiceProvider = services,
                ValidationOptions = validationOptions,
                CurrentValidationPath = string.Empty
            };
            await typeInfo.ValidateAsync(request, context, cancellationToken);

            List<ValidationResult> generatedResults = [];
            if (context.ValidationErrors is { } validationErrors)
            {
                foreach (KeyValuePair<string, IReadOnlyList<ValidationError>> entry in validationErrors)
                {
                    foreach (ValidationError error in entry.Value)
                    {
                        string member = string.IsNullOrWhiteSpace(error.Path) ? entry.Key : error.Path!;
                        generatedResults.Add(
                            new ValidationResult(
                                string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Invalid value." : error.ErrorMessage!,
                                [member]
                            )
                        );
                    }
                }
            }

            return generatedResults;
        }

        ValidationContext validationContext = new(request, services, null);
        List<ValidationResult> dataAnnotationResults = [];
        Validator.TryValidateObject(request, validationContext, dataAnnotationResults, validateAllProperties: true);
        return dataAnnotationResults;
    }
}