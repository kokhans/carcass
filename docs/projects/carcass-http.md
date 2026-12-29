# Carcass.Http

`Carcass.Http` provides ASP.NET Core HTTP pipeline bootstrap, correlation handling, security headers, telemetry, ProblemDetails mapping, validation helpers, Result HTTP mapping, identity accessors, claims helpers, CORS, rate limiting, output caching, response compression, and health endpoint mapping.

## Install

```bash
dotnet add package Carcass.Http
```

## Composition

```csharp
using Carcass.Http.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttp(configuration);
services.AddCarcassHttp(options =>
{
    options.CorrelationHeaderName = "X-Correlation-Id";
    options.IncludeExceptionDetails = false;
    options.EnableRateLimiting = true;
    options.EnableHealthChecks = true;
    options.HealthCheckPath = "/health";
});

WebApplication app = builder.Build();
app.UseCarcassHttp();
app.MapCarcassHealthChecks();
```

`AddCarcassHttp` binds `Carcass:Http` configuration, validates options, registers ProblemDetails, .NET validation services, CORS, HTTP accessors, optional health checks, output cache, response compression, and rate limiting.

## Middleware Pipeline

`UseCarcassHttp` composes middleware in this order:

1. Forwarded headers when configured.
2. Response compression when enabled.
3. `CorrelationIdMiddleware`.
4. `SecurityHeadersMiddleware`.
5. `HttpTelemetryMiddleware`.
6. `ExceptionHandlingMiddleware`.
7. Rate limiter when enabled.
8. Output cache when enabled.

### CorrelationIdMiddleware

- Reads the configured incoming header.
- Rejects header values longer than `MaxCorrelationIdLength`.
- Rejects header values containing control characters.
- Generates a value when missing and `GenerateCorrelationIdWhenMissing` is true.
- Stores the value in `HttpContext.Items[CorrelationIdMiddleware.HttpContextItemKey]`.
- Writes the response header through `OnStarting`.

### SecurityHeadersMiddleware

Adds configured headers:

- `X-Content-Type-Options`: `nosniff` by default.
- `X-Frame-Options`: `DENY` by default.
- `Referrer-Policy`: `no-referrer` by default.
- `Content-Security-Policy`: optional.
- `Permissions-Policy`: permissions policy by default.
- `Strict-Transport-Security` for HTTPS requests when enabled.

### HttpTelemetryMiddleware

Reuses the current activity when present and creates an `Activity` otherwise. Emits:

- `carcass.http.requests` counter.
- `carcass.http.request.duration` histogram.
- Tags for HTTP method, path, scheme, status code, correlation identifier, tenant identifier, and user identifier.

### ExceptionHandlingMiddleware

Catches unhandled exceptions when the response has not started, logs the exception with method and path, maps it through `CarcassProblemDetailsFactory`, and writes `application/problem+json`. Client cancellation is ignored when the request is aborted.

## Validation Helper

`ValidationEndpointExtensions.ValidateAsync` validates request models for minimal API endpoints.

```csharp
using Carcass.Http.Validation;
using Microsoft.AspNetCore.Http;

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
            new PlaceOrderCommand(OrderId.New(), request.Amount, request.Currency, request.CustomerName),
            cancellationToken
        );
        return Results.Created($"/orders/{orderId}", new PlaceOrderResponse(orderId));
    }
);
```

Behavior:

- Uses `.NET 11` validation metadata when available.
- Falls back to `Validator.TryValidateObject` for non-generated or plain types.
- Honors cancellation before and during asynchronous validation.
- Returns HTTP 400 `application/problem+json` with an `errors` dictionary keyed by member name.
- Deduplicates repeated messages for the same member.

## ProblemDetails Mapping

| Failure                                           | Status | Extensions                |
| ------------------------------------------------- | ------ | ------------------------- |
| Validation failure                                | 400    | `errors`                  |
| `DomainException` with `Validation`               | 400    | `code`, optional `errors` |
| `DomainException` with `RuleViolation`            | 422    | `code`, optional `errors` |
| `DomainException` with `NotFound`                 | 404    | `code`                    |
| `DomainException` with `Conflict`                 | 409    | `code`                    |
| `DomainException` with `Forbidden`                | 403    | `code`                    |
| `ArgumentException`                               | 400    | none                      |
| `UnauthorizedAccessException`                     | 403    | none                      |
| `KeyNotFoundException` / `FileNotFoundException`  | 404    | none                      |
| `OperationCanceledException` / `TimeoutException` | 408    | none                      |
| `NotImplementedException`                         | 501    | none                      |
| Other exceptions                                  | 500    | optional `exceptionType`  |

All problem details include `traceId` from the current activity or HTTP trace identifier and `correlationId` when correlation middleware runs. `IncludeExceptionDetails` controls exception messages and `exceptionType`.

`CarcassProblemDetailsFactory` exposes:

- `FromException`
- `FromValidationResults`
- `FromResult`
- `MapStatusCode`
- `GetTitle`

## Result HTTP Mapping

`Result<T>.ToHttpResult()` writes:

- HTTP 200 with JSON payload for a successful result.
- Mapped status from `FailureException` or HTTP 400 for a failed result.
- `application/problem+json` for failures.

```csharp
using Carcass.Core;
using Carcass.Http.Results;

Result<OrderView> result = await handler.HandleAsync(orderId, cancellationToken);
return result.ToHttpResult();
```

Use `Result<T>` only where the handler contract expects a recoverable outcome. Validation failures and domain exceptions use the validation helper and ProblemDetails mapping.

## Identity and Claims

### User Identity Provider

```csharp
using Carcass.Http.Settings;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttpUserIdentityProvider(new HttpUserIdentityProviderSettings("sub"));
services.AddCarcassHttpUserIdAccessor();
```

`HttpUserIdentityProvider` reads the configured claim from the current principal. `HttpUserIdAccessor` exposes the value through `IUserIdAccessor`. Register `AddCarcassLoggerAdapterFactory()` because the identity provider uses the Carcass logger adapter.

### Claims Helpers

```csharp
using Carcass.Http.Extensions;
using System.Security.Claims;

ClaimsPrincipal principal = httpContext.User;
bool hasRole = principal.HasClaim(ClaimTypes.Role, "orders-admin");
bool hasPermission = principal.HasPermission("orders.write");
IReadOnlyCollection<string> permissions = principal.GetPermissions();
```

`HasClaim` matches claim type case-insensitively and optional value exactly. `HasPermission` supports exact names, `*`, and prefix wildcards such as `orders.*`. `GetPermissions` splits permission claims on spaces and commas and includes `scope` and `scp` values when using the default permission claim type.

## CORS, Rate Limiting, Caching, and Compression

```csharp
using Carcass.Http.Options;

services.AddCarcassCors(new CorsOptions
{
    AllowedOrigins = ["https://app.example.com"],
    AllowedHeaders = ["Authorization", "Content-Type", "X-Tenant-Id"],
    AllowedMethods = ["GET", "POST"],
    ExposedHeaders = ["X-Correlation-Id"],
    AllowCredentials = true,
    PreflightMaxAgeSeconds = 600
});
```

- CORS requires at least one allowed origin.
- Empty headers or methods arrays allow any header or method.
- Rate limiting uses a fixed window partitioned by remote IP address.
- Output cache registration is enabled by default; apply caching only to safe endpoints.
- Response compression is enabled for HTTPS when registered.

## Health Endpoints

`MapCarcassHealthChecks()` maps `HealthCheckPath` when `EnableHealthChecks` is true. Register health checks from `Carcass.Data.Core` and provider packages.

```csharp
using Carcass.Data.Core.HealthChecks;
using Carcass.Data.EntityFrameworkCore.HealthChecks;

services.AddHealthChecks()
    .AddCheck<OutboxHealthCheck>("outbox")
    .AddCheck<EntityFrameworkCoreStorageHealthCheck<OrdersDbContext>>("storage");
```

## Configuration

See `docs/guides/http-api-contracts.md` for the complete `CarcassHttpOptions` table and troubleshooting matrix.

## Failure and Security Notes

- Keep `IncludeExceptionDetails` false in production.
- Do not cache tenant-specific or user-specific responses without a matching cache key.
- Use TLS termination and trusted forwarded header configuration at the proxy boundary.
- Rate limiting is process-local; use infrastructure throttling for multi-instance deployments.
- Health endpoints should not expose internal connection strings or diagnostics.
- Validate all request models before calling handlers.

