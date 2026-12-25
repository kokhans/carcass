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
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using Carcass.Core.Exceptions;
using Carcass.Http.Errors;
using Carcass.Http.Middlewares;
using Carcass.Http.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Validation;
using Shouldly;
using Xunit;

namespace Carcass.Http.UnitTests;

public sealed class ValidationAndProblemDetailsTests
{
    [Fact]
    public async Task GivenInvalidDataAnnotationsRequest_WhenValidated_ThenShouldReturnValidationProblem()
    {
        DefaultHttpContext httpContext = CreateHttpContext();
        InvalidRequest request = new() { Name = "", Count = 20 };

        IResult? result = await request.ValidateAsync(httpContext);
        DefaultHttpContext responseContext = CreateHttpContext();
        result.ShouldNotBeNull();
        await result.ExecuteAsync(responseContext);

        responseContext.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        responseContext.Response.ContentType.ShouldBe("application/problem+json");
        responseContext.Response.Body.Position = 0;
        using JsonDocument document = await JsonDocument.ParseAsync(responseContext.Response.Body);
        JsonElement root = document.RootElement;
        root.GetProperty("title").GetString().ShouldBe("Validation failed.");
        root.GetProperty("traceId").GetString().ShouldBe("trace-1");
        root.GetProperty("correlationId").GetString().ShouldBe("correlation-1");
        JsonElement errors = root.GetProperty("errors");
        errors.GetProperty("Name").EnumerateArray().Any(value => value.GetString()!.Contains("required")).ShouldBeTrue();
        errors.GetProperty("Count").EnumerateArray().Any(value => value.GetString()!.Contains("10")).ShouldBeTrue();
    }

    [Fact]
    public async Task GivenValidRequest_WhenValidated_ThenShouldReturnNull()
    {
        DefaultHttpContext httpContext = CreateHttpContext();
        ValidRequest request = new() { Name = "valid" };

        IResult? result = await request.ValidateAsync(httpContext);

        result.ShouldBeNull();
    }

    [Fact]
    public async Task GivenAsyncValidationResolver_WhenValidated_ThenShouldAwaitAsyncResolution()
    {
        ValidationOptions options = new();
        options.Resolvers.Add(new FakeValidationResolver());
        await using ServiceProvider services = new ServiceCollection()
            .AddOptions()
            .AddLogging()
            .AddSingleton(options)
            .BuildServiceProvider();
        DefaultHttpContext httpContext = CreateHttpContext();
        httpContext.RequestServices = services;
        ValidRequest request = new() { Name = "valid" };

        IResult? result = await request.ValidateAsync(httpContext);
        DefaultHttpContext responseContext = CreateHttpContext();
        result.ShouldNotBeNull();
        await result.ExecuteAsync(responseContext);
        responseContext.Response.Body.Position = 0;
        using JsonDocument document = await JsonDocument.ParseAsync(responseContext.Response.Body);

        document.RootElement.GetProperty("errors").GetProperty("Name")[0].GetString()
            .ShouldBe("Async validation failed.");
    }

    [Fact]
    public void GivenDomainFailures_WhenMapped_ThenShouldReturnStableProblemDetails()
    {
        DefaultHttpContext httpContext = CreateHttpContext();
        DomainException conflict = new(
            "Order is already closed.",
            "orders.closed",
            DomainFailureKind.Conflict
        );

        ProblemDetails problem = CarcassProblemDetailsFactory.FromException(conflict, false, httpContext);

        problem.Status.ShouldBe(StatusCodes.Status409Conflict);
        problem.Title.ShouldBe("Conflict");
        problem.Detail.ShouldBe("Order is already closed.");
        problem.Extensions["code"].ShouldBe("orders.closed");
        problem.Extensions["traceId"].ShouldBe("trace-1");
        problem.Extensions["correlationId"].ShouldBe("correlation-1");

        DomainException ruleViolation = new(
            "Amount must be positive.",
            "orders.invalid-amount",
            DomainFailureKind.RuleViolation,
            new Dictionary<string, string[]> { ["amount"] = ["Amount must be positive."] }
        );
        ProblemDetails ruleProblem = CarcassProblemDetailsFactory.FromException(ruleViolation);
        ruleProblem.Status.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        ruleProblem.Extensions["errors"].ShouldBe(ruleViolation.Errors);
        CarcassProblemDetailsFactory.FromException(
            new DomainException("Missing.", "orders.missing", DomainFailureKind.NotFound)
        ).Status.ShouldBe(StatusCodes.Status404NotFound);
        CarcassProblemDetailsFactory.FromException(
            new DomainException("Forbidden.", "orders.forbidden", DomainFailureKind.Forbidden)
        ).Status.ShouldBe(StatusCodes.Status403Forbidden);
        CarcassProblemDetailsFactory.FromException(
            new DomainException("Invalid.", "orders.invalid", DomainFailureKind.Validation)
        ).Status.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public void GivenValidationResults_WhenCreatingProblem_ThenShouldIncludeRequestMetadata()
    {
        DefaultHttpContext httpContext = CreateHttpContext();

        ProblemDetails problem = CarcassProblemDetailsFactory.FromValidationResults(
            [new ValidationResult("Name is required.", ["Name"])],
            httpContext: httpContext
        );

        problem.Status.ShouldBe(StatusCodes.Status400BadRequest);
        problem.Extensions["traceId"].ShouldBe("trace-1");
        problem.Extensions["correlationId"].ShouldBe("correlation-1");
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        DefaultHttpContext context = new();
        context.TraceIdentifier = "trace-1";
        context.Items[CorrelationIdMiddleware.HttpContextItemKey] = "correlation-1";
        context.Response.Body = new MemoryStream();
        context.RequestServices = new ServiceCollection()
            .AddOptions()
            .AddLogging()
            .BuildServiceProvider();
        return context;
    }

    private sealed class InvalidRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Range(1, 10)]
        public int Count { get; set; }
    }

    private sealed class ValidRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;
    }

    private sealed class FakeValidationResolver : IValidatableInfoResolver
    {
        public bool TryGetValidatableTypeInfo(Type type, [NotNullWhen(true)] out IValidatableTypeInfo? info)
        {
            if (type == typeof(ValidRequest))
            {
                info = new FakeValidatableTypeInfo();
                return true;
            }

            info = null;
            return false;
        }

        public bool TryGetValidatableParameterInfo(
            ParameterInfo parameter,
            [NotNullWhen(true)] out IValidatableParameterInfo? info
        )
        {
            info = null;
            return false;
        }
    }

    private sealed class FakeValidatableTypeInfo : IValidatableTypeInfo
    {
        public void Validate(object? value, ValidateContext context) =>
            context.AddValidationError(
                new ValidationError
                {
                    Name = "Name",
                    Path = "Name",
                    ErrorMessage = "Validation failed.",
                    Container = value
                }
            );

        public Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.AddValidationError(
                new ValidationError
                {
                    Name = "Name",
                    Path = "Name",
                    ErrorMessage = "Async validation failed.",
                    Container = value
                }
            );
            return Task.CompletedTask;
        }

        public bool TryFindProperty(
            string name,
            ValidationOptions options,
            [NotNullWhen(true)] out IValidatablePropertyInfo? property
        )
        {
            property = null;
            return false;
        }
    }
}