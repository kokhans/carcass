# HTTP API Contracts

`Carcass.Http` provides a production-oriented ASP.NET Core pipeline for correlation, security headers, telemetry, exception handling, validation, ProblemDetails responses, Result mapping, identity accessors, CORS, rate limiting, output caching, response compression, and health check endpoints.

## Registration

```csharp
using Carcass.Http.Options;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttp(configuration);
services.AddCarcassHttp(options =>
{
    options.CorrelationHeaderName = "X-Correlation-Id";
    options.EnableRateLimiting = true;
    options.EnableHealthChecks = true;
    options.HealthCheckPath = "/health";
    options.EnableOutputCache = true;
    options.EnableResponseCompression = true;
    options.IncludeExceptionDetails = false;
});
```

`AddCarcassHttp` binds `Carcass:Http`, validates options, registers `ProblemDetails`, .NET validation services, CORS, HTTP accessors, optional health checks, output cache, response compression, and rate limiting.

## Middleware Order

`UseCarcassHttp` registers middleware in this order:

1. Forwarded headers when configured.
2. Response compression when enabled.
3. `CorrelationIdMiddleware`.
4. `SecurityHeadersMiddleware`.
5. `HttpTelemetryMiddleware`.
6. `ExceptionHandlingMiddleware`.
7. Rate limiter when enabled.
8. Output cache when enabled.

```csharp
using Microsoft.AspNetCore.Builder;

WebApplication app = builder.Build();
app.UseCarcassHttp();
app.MapCarcassHealthChecks();
app.Run();
```

`UseCarcassHttp` must run after `UseCarcassMultitenancy<TTenant>` when tenant resolution is required by telemetry or logging, because the telemetry middleware reads the ambient tenant accessor.

## Correlation Flow

`CorrelationIdMiddleware`:

- Accepts an incoming correlation header when it is shorter than `MaxCorrelationIdLength` and contains no control characters.
- Generates `Guid.NewGuid().ToString("N")` when missing and `GenerateCorrelationIdWhenMissing` is true.
- Stores the value in `HttpContext.Items` under `CorrelationIdMiddleware.HttpContextItemKey`.
- Writes the header to every response through `OnStarting`.

`HttpCorrelationIdAccessor` reads the current request value for logging, events, and outbox messages.

```csharp
using Carcass.Core.Accessors.CorrelationId.Abstracts;

string? correlationId = correlationIdAccessor.TryGetCorrelationId();
```

## Validation Helper

`ValidationEndpointExtensions.ValidateAsync` validates a request model with .NET 11 asynchronous validation when validation metadata is available and falls back to `Validator.TryValidateObject` for other types.

```csharp
using Carcass.Http.Validation;
using Microsoft.AspNetCore.Http;

public sealed record PlaceOrderRequest
{
    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Amount { get; init; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; init; } = string.Empty;
}

app.MapPost(
    "/orders",
    async (
        PlaceOrderRequest request,
        HttpContext httpContext,
        PlaceOrderHandler handler,
        CancellationToken cancellationToken
    ) =>
    {
        IResult? validationFailure = await request.ValidateAsync(httpContext, cancellationToken);
        if (validationFailure is not null)
            return validationFailure;

        Guid orderId = await handler.HandleAsync(
            new PlaceOrderCommand(request.Amount, request.Currency),
            cancellationToken
        );
        return Results.Created($"/orders/{orderId}", new PlaceOrderResponse(orderId));
    }
);
```

Validation failures return HTTP 400 with `application/problem+json` and an `errors` dictionary keyed by member name. Multiple errors are grouped by member and duplicate messages are removed.

Cancellation is honored before and during asynchronous validation. A canceled request throws `OperationCanceledException` rather than returning a validation problem.

## ProblemDetails Mapping

`CarcassProblemDetailsFactory` maps exceptions to deterministic status codes.

| Exception or condition                 | Status | Details                      |
| -------------------------------------- | ------ | ---------------------------- |
| `ValidationException`                  | 400    | `errors` extension           |
| `DomainException` with `Validation`    | 400    | `code` and optional `errors` |
| `DomainException` with `RuleViolation` | 422    | `code` and optional `errors` |
| `DomainException` with `NotFound`      | 404    | `code`                       |
| `DomainException` with `Conflict`      | 409    | `code`                       |
| `DomainException` with `Forbidden`     | 403    | `code`                       |
| `ArgumentException`                    | 400    | Problem detail               |
| `UnauthorizedAccessException`          | 403    | Problem detail               |
| `KeyNotFoundException`                 | 404    | Problem detail               |
| `FileNotFoundException`                | 404    | Problem detail               |
| `OperationCanceledException`           | 408    | Problem detail               |
| `TimeoutException`                     | 408    | Problem detail               |
| `NotImplementedException`              | 501    | Problem detail               |
| Other exceptions                       | 500    | Problem detail               |

Problem responses include `traceId` from the current activity or HTTP trace identifier and `correlationId` when the correlation middleware ran. `IncludeExceptionDetails` controls whether exception messages and the `exceptionType` extension are exposed. Keep it disabled in production.

```csharp
using Carcass.Core.Exceptions;
using Carcass.Sample.Orders.Domain;

OrderAmount amount = OrderAmount.Create(request.Amount, request.Currency);
```

When `OrderAmount.Create` throws `DomainException` with code `orders.invalid-amount`, the HTTP middleware returns 400 with:

```json
{
    "type": "https://httpstatuses.io/400",
    "title": "Bad Request",
    "status": 400,
    "detail": "Order amount must be greater than zero.",
    "code": "orders.invalid-amount",
    "traceId": "...",
    "correlationId": "..."
}
```

## Result Mapping

`Result<T>.ToHttpResult()` writes a successful payload as JSON or a failed result as `application/problem+json`.

```csharp
using Carcass.Core;
using Carcass.Http.Results;

Result<OrderView> result = await handler.HandleAsync(orderId, cancellationToken);
return result.ToHttpResult();
```

A successful result returns HTTP 200. A failed result uses the mapped status from `FailureException` or HTTP 400 when only a failure reason is present. Use `Result<T>` only where the handler contract expects a recoverable failure.

## Identity and Claims

Register the optional identity provider:

```csharp
using Carcass.Http.Settings;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttpUserIdentityProvider(new HttpUserIdentityProviderSettings("sub"));
services.AddCarcassHttpUserIdAccessor();
```

`HttpUserIdentityProvider` reads the configured user identifier claim from the current principal. `HttpUserIdAccessor` exposes the value through `IUserIdAccessor`.

Claim helpers:

```csharp
using Carcass.Http.Extensions;
using System.Security.Claims;

ClaimsPrincipal principal = httpContext.User;
bool hasRole = principal.HasClaim(ClaimTypes.Role, "orders-admin");
bool canWrite = principal.HasPermission("orders.write");
IReadOnlyCollection<string> permissions = principal.GetPermissions();
```

`HasPermission` supports exact matches, `*`, and prefix wildcards such as `orders.*`. When the permission claim type is the default `permission`, values from `scope` and `scp` claims are included.

## CORS

```csharp
using Carcass.Http.Options;

services.AddCarcassCors(new CorsOptions
{
    AllowedOrigins = ["https://app.example.com"],
    AllowedHeaders = ["Authorization", "Content-Type", "X-Tenant-Id"],
    AllowedMethods = ["GET", "POST", "PUT", "DELETE"],
    ExposedHeaders = ["X-Correlation-Id"],
    AllowCredentials = true,
    PreflightMaxAgeSeconds = 600
});
```

Empty headers and methods arrays mean any header or method is allowed. At least one allowed origin is required.

## Rate Limiting and Caching

Rate limiting uses a fixed window partitioned by remote IP address. Defaults are 100 permits per 60 seconds. For multi-instance applications, replace the limiter with a distributed implementation or disable the built-in limiter and configure infrastructure-level throttling.

Output cache registration is enabled by default. Apply output caching explicitly to endpoints that are safe to cache. Do not cache responses with tenant or user-specific data unless the cache key includes the relevant context.

## Health Checks

`MapCarcassHealthChecks()` maps the configured health path when `EnableHealthChecks` is true. The endpoint returns ASP.NET Core health check results.

```csharp
using Carcass.Data.Core.HealthChecks;
using Carcass.Data.EntityFrameworkCore.HealthChecks;
using Microsoft.Extensions.DependencyInjection;

services.AddHealthChecks()
    .AddCheck<OutboxHealthCheck>("outbox")
    .AddCheck<EntityFrameworkCoreStorageHealthCheck<OrdersDbContext>>("storage");
```

## Configuration Reference

| Option                                 | Default                                    | Purpose                                   |
| -------------------------------------- | ------------------------------------------ | ----------------------------------------- |
| `CorrelationHeaderName`                | `X-Correlation-Id`                         | Request and response correlation header   |
| `MaxCorrelationIdLength`               | `128`                                      | Largest accepted correlation identifier   |
| `GenerateCorrelationIdWhenMissing`     | `true`                                     | Generates missing correlation identifiers |
| `EnableSecurityHeaders`                | `true`                                     | Adds security response headers            |
| `ContentTypeOptionsHeaderValue`        | `nosniff`                                  | `X-Content-Type-Options`                  |
| `FrameOptionsHeaderValue`              | `DENY`                                     | `X-Frame-Options`                         |
| `ReferrerPolicyHeaderValue`            | `no-referrer`                              | `Referrer-Policy`                         |
| `ContentSecurityPolicyHeaderValue`     | `null`                                     | Optional `Content-Security-Policy`        |
| `PermissionsPolicyHeaderValue`         | `camera=(), microphone=(), geolocation=()` | `Permissions-Policy`                      |
| `EnableStrictTransportSecurity`        | `true`                                     | Adds HSTS for HTTPS                       |
| `StrictTransportSecurityMaxAgeSeconds` | `31536000`                                 | HSTS max age                              |
| `ForwardedHeaders`                     | `None`                                     | Forwarded header processing               |
| `EnableRateLimiting`                   | `true`                                     | Registers and enables rate limiting       |
| `RateLimitPermitLimit`                 | `100`                                      | Permits per window                        |
| `RateLimitWindowSeconds`               | `60`                                       | Window in seconds                         |
| `EnableHealthChecks`                   | `true`                                     | Registers health checks                   |
| `HealthCheckPath`                      | `/health`                                  | Health check endpoint path                |
| `EnableOutputCache`                    | `true`                                     | Registers output cache                    |
| `EnableResponseCompression`            | `true`                                     | Registers response compression            |
| `EnableTelemetry`                      | `true`                                     | Enriches activity tags and metrics        |
| `IncludeExceptionDetails`              | `false`                                    | Exposes exception details                 |

## Troubleshooting

- **Validation returns 500:** Ensure the request mapper can write the validation problem and the endpoint has JSON options registered. In tests, register `services.AddOptions()` and `services.AddLogging()` with the request services.
- **Correlation ID is missing:** Check that `UseCarcassHttp` runs before the endpoint and that the incoming header is not too long or contains control characters.
- **Domain exception returns 500:** Ensure `ExceptionHandlingMiddleware` is active and the exception type is `DomainException`, not a custom unrelated exception.
- **Tenant is missing in HTTP telemetry:** Register tenant resolution middleware before `UseCarcassHttp`.
- **Rate limiter blocks integration tests:** Set `EnableRateLimiting = false` in the test host or configure a higher permit limit.

