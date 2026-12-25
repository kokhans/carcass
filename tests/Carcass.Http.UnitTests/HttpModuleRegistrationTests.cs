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
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Carcass.Core;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Http.Accessors.CorrelationId;
using Carcass.Http.Errors;
using Carcass.Http.Extensions;
using Carcass.Http.Middlewares;
using Carcass.Http.Options;
using Carcass.Http.Results;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace Carcass.Http.UnitTests;

public sealed class HttpModuleRegistrationTests
{
    [Fact]
    public async Task GivenCorsOptions_WhenAddCarcassCorsWithOrigins_ThenShouldRegisterPolicy()
    {
        // Arrange
        ServiceCollection services = new();
        Carcass.Http.Options.CorsOptions options = new()
        {
            AllowedOrigins = ["https://example.com"],
            AllowedHeaders = ["X-Tenant-Id"],
            AllowedMethods = ["GET"],
            ExposedHeaders = ["X-Correlation-Id"],
            AllowCredentials = true,
            PreflightMaxAgeSeconds = 600
        };

        // Act
        services.AddCarcassCors(options);
        using ServiceProvider provider = services.BuildServiceProvider();
        ICorsPolicyProvider policyProvider = provider.GetRequiredService<ICorsPolicyProvider>();

        // Assert
        CorsPolicy? policy = await policyProvider.GetPolicyAsync(new DefaultHttpContext(), "Carcass");
        policy.ShouldNotBeNull();
        policy.Origins.ShouldContain("https://example.com");
        policy.Headers.ShouldContain("X-Tenant-Id");
        policy.Methods.ShouldContain("GET");
        policy.ExposedHeaders.ShouldContain("X-Correlation-Id");
        policy.SupportsCredentials.ShouldBeTrue();
        policy.PreflightMaxAge.ShouldBe(TimeSpan.FromSeconds(600));
    }

    [Fact]
    public void GivenEmptyAllowedOrigins_WhenAddCarcassCors_ThenShouldThrowArgumentException()
    {
        // Arrange
        ServiceCollection services = new();
        Carcass.Http.Options.CorsOptions options = new();

        // Act & Assert
        Should.Throw<ArgumentException>(() => services.AddCarcassCors(options));
    }

    [Fact]
    public void GivenConfiguration_WhenAddCarcassHttp_ThenShouldBindOptionsAndRegisterScopedAccessors()
    {
        // Arrange
        ServiceCollection services = new();
        IConfiguration configuration = CreateConfiguration(
            ("Carcass:Http:CorrelationHeaderName", "X-Trace-Id"),
            ("Carcass:Http:MaxCorrelationIdLength", "64"),
            ("Carcass:Http:EnableRateLimiting", "false"),
            ("Carcass:Http:EnableHealthChecks", "false"),
            ("Carcass:Http:EnableOutputCache", "false"),
            ("Carcass:Http:EnableResponseCompression", "false")
        );

        // Act
        services.AddCarcassHttp(configuration);
        using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);
        using IServiceScope scope = provider.CreateScope();
        CarcassHttpOptions options = provider.GetRequiredService<CarcassHttpOptions>();

        // Assert
        options.CorrelationHeaderName.ShouldBe("X-Trace-Id");
        options.MaxCorrelationIdLength.ShouldBe(64);
        options.EnableRateLimiting.ShouldBeFalse();
        scope.ServiceProvider.GetRequiredService<ICorrelationIdAccessor>()
            .ShouldBeAssignableTo<HttpCorrelationIdAccessor>();
        scope.ServiceProvider.GetRequiredService<IUserIdAccessor>().ShouldNotBeNull();
        services.Single(descriptor => descriptor.ServiceType == typeof(ICorrelationIdAccessor))
            .Lifetime.ShouldBe(ServiceLifetime.Scoped);
        services.Single(descriptor => descriptor.ServiceType == typeof(IUserIdAccessor))
            .Lifetime.ShouldBe(ServiceLifetime.Scoped);
        services.Any(descriptor => descriptor.ServiceType == typeof(IValidateOptions<CarcassHttpOptions>))
            .ShouldBeTrue();
    }

    [Fact]
    public void GivenInvalidHttpOptions_WhenAddCarcassHttp_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        ServiceCollection services = new();

        // Act & Assert
        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            services.AddCarcassHttp(options => options.HealthCheckPath = "health")
        );
        exception.Message.ShouldContain("Health check path");
    }

    [Fact]
    public async Task GivenIncomingCorrelationId_WhenCorrelationMiddlewareInvokes_ThenShouldPropagateIt()
    {
        // Arrange
        const string correlationId = "client-correlation";
        DefaultHttpContext context = new();
        context.Request.Headers["X-Correlation-Id"] = correlationId;
        CarcassHttpOptions options = new();
        bool observedNext = false;
        CorrelationIdMiddleware middleware = new(nextContext =>
            {
                observedNext = true;
                nextContext.Items[CorrelationIdMiddleware.HttpContextItemKey].ShouldBe(correlationId);
                return Task.CompletedTask;
            },
            options
        );

        // Act
        await middleware.InvokeAsync(context);
        await context.Response.StartAsync();

        // Assert
        observedNext.ShouldBeTrue();
        context.Response.Headers[options.CorrelationHeaderName].ToString().ShouldBe(correlationId);
    }

    [Fact]
    public async Task GivenMissingOrUnsafeCorrelationId_WhenCorrelationMiddlewareInvokes_ThenShouldGenerateSafeId()
    {
        // Arrange
        DefaultHttpContext context = new();
        context.Request.Headers["X-Correlation-Id"] = new string('x', 300);
        CarcassHttpOptions options = new();
        CorrelationIdMiddleware middleware = new(_ => Task.CompletedTask, options);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        string generated = context.Items[CorrelationIdMiddleware.HttpContextItemKey].ShouldBeOfType<string>();
        generated.Length.ShouldBeLessThanOrEqualTo(options.MaxCorrelationIdLength);
        Guid.TryParseExact(generated, "N", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task GivenHttpsRequest_WhenSecurityHeadersMiddlewareInvokes_ThenShouldAddHeaders()
    {
        // Arrange
        DefaultHttpContext context = new();
        context.Request.IsHttps = true;
        CarcassHttpOptions options = new()
        {
            ContentSecurityPolicyHeaderValue = "default-src 'self'"
        };
        SecurityHeadersMiddleware middleware = new(_ => Task.CompletedTask, options);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.Headers["X-Content-Type-Options"].ToString().ShouldBe("nosniff");
        context.Response.Headers["X-Frame-Options"].ToString().ShouldBe("DENY");
        context.Response.Headers["Referrer-Policy"].ToString().ShouldBe("no-referrer");
        context.Response.Headers["Content-Security-Policy"].ToString().ShouldBe("default-src 'self'");
        context.Response.Headers["Permissions-Policy"].ToString().ShouldContain("camera=()");
        context.Response.Headers["Strict-Transport-Security"].ToString().ShouldContain("max-age=31536000");
    }

    [Fact]
    public async Task GivenUnhandledArgumentException_WhenExceptionMiddlewareInvokes_ThenShouldWriteProblemDetails()
    {
        // Arrange
        DefaultHttpContext context = new();
        context.Response.Body = new MemoryStream();
        context.RequestServices = new ServiceCollection().BuildServiceProvider();
        CarcassHttpOptions options = new();
        ExceptionHandlingMiddleware middleware = new(
            _ => throw new ArgumentException("Invalid payload."),
            options
        );

        // Act
        await middleware.InvokeAsync(context);
        context.Response.Body.Position = 0;

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        context.Response.ContentType.ShouldStartWith("application/problem+json");
        using JsonDocument document = await JsonDocument.ParseAsync(context.Response.Body);
        document.RootElement.GetProperty("status").GetInt32().ShouldBe(400);
        document.RootElement.GetProperty("title").GetString().ShouldBe("Bad Request");
        document.RootElement.TryGetProperty("detail", out _).ShouldBeFalse();
    }

    [Fact]
    public void GivenValidationFailure_WhenProblemDetailsCreated_ThenShouldIncludeErrors()
    {
        // Arrange
        ValidationResult validationResult = new("The field is required.", ["Name"]);

        // Act
        ProblemDetails problem = CarcassProblemDetailsFactory.FromValidationResults([validationResult]);

        // Assert
        problem.Status.ShouldBe(StatusCodes.Status400BadRequest);
        problem.Title.ShouldBe("Validation failed.");
        problem.Extensions["errors"].ShouldBeOfType<Dictionary<string, string[]>>()["Name"]
            .ShouldContain("The field is required.");
        CarcassProblemDetailsFactory.MapStatusCode(new UnauthorizedAccessException()).ShouldBe(403);
        CarcassProblemDetailsFactory.MapStatusCode(new KeyNotFoundException()).ShouldBe(404);
        CarcassProblemDetailsFactory.MapStatusCode(new NotImplementedException()).ShouldBe(501);
        CarcassProblemDetailsFactory.MapStatusCode(new InvalidOperationException()).ShouldBe(500);
    }

    [Fact]
    public async Task GivenFailedResult_WhenToHttpResultExecutes_ThenShouldWriteProblemDetails()
    {
        // Arrange
        DefaultHttpContext context = CreateHttpContext();
        Result<int> result = Result<int>.Fail(
            new KeyNotFoundException("missing"),
            "The item is missing."
        );

        // Act
        await result.ToHttpResult().ExecuteAsync(context);
        context.Response.Body.Position = 0;

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        using JsonDocument document = await JsonDocument.ParseAsync(context.Response.Body);
        document.RootElement.GetProperty("detail").GetString().ShouldBe("The item is missing.");
    }

    [Fact]
    public async Task GivenSuccessfulResult_WhenToHttpResultExecutes_ThenShouldWritePayload()
    {
        // Arrange
        DefaultHttpContext context = CreateHttpContext();

        // Act
        await Result<int>.Success(42).ToHttpResult().ExecuteAsync(context);
        context.Response.Body.Position = 0;

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        using JsonDocument document = await JsonDocument.ParseAsync(context.Response.Body);
        document.RootElement.GetInt32().ShouldBe(42);
    }

    [Fact]
    public void GivenPermissionClaims_WhenCheckingPermissions_ThenShouldRespectWildcardsAndScopes()
    {
        // Arrange
        ClaimsPrincipal principal = new(new ClaimsIdentity(
                [
                    new Claim("permission", "orders.read"),
                    new Claim("scope", "orders.write billing.read")
                ]
            )
        );

        // Act & Assert
        principal.HasPermission("orders.read").ShouldBeTrue();
        principal.HasPermission("orders.write").ShouldBeTrue();
        principal.HasPermission("orders.delete").ShouldBeFalse();
        principal.GetPermissions().ShouldContain("orders.read");

        ClaimsPrincipal wildcard = new(new ClaimsIdentity([new Claim("permission", "orders.*")]));
        wildcard.HasPermission("orders.delete").ShouldBeTrue();
        wildcard.HasClaim("permission", "orders.*").ShouldBeTrue();
        principal.HasClaim("permission", "orders.read").ShouldBeTrue();
    }

    private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(
                values.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value))
            )
            .Build();

    private static DefaultHttpContext CreateHttpContext()
    {
        DefaultHttpContext context = new();
        context.Response.Body = new MemoryStream();
        ServiceCollection services = new();
        services.AddOptions();
        context.RequestServices = services.BuildServiceProvider();
        return context;
    }
}