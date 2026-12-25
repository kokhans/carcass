# Carcass.Http

ASP.NET Core HTTP pipeline bootstrap, correlation handling, security headers, ProblemDetails mapping, scoped identity accessors, claims and permission helpers, CORS, health checks, rate limiting, output cache, response compression, and OpenTelemetry semantic attributes.

## Installation

```bash
dotnet add package Carcass.Http
```

## Quickstart

```csharp
using Carcass.Http.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttp(configuration);

WebApplication app = builder.Build();
app.UseCarcassHttp();
app.MapCarcassHealthChecks();

app.MapGet("/orders/{id:guid}", async (Guid id) =>
{
    Result<Order> result = await LoadOrderAsync(id);
    return result.ToHttpResult();
});
```

## Dependency Injection

```csharp
using Carcass.Http.Options;
using Microsoft.Extensions.DependencyInjection;

services.AddCarcassHttp(configuration);
services.AddCarcassHttp(options =>
{
    options.CorrelationHeaderName = "X-Correlation-Id";
    options.EnableRateLimiting = true;
    options.HealthCheckPath = "/health";
});
services.AddCarcassCors(new CorsOptions
{
    AllowedOrigins = ["https://app.example.com"],
    AllowedHeaders = ["Authorization", "X-Tenant-Id"],
    AllowedMethods = ["GET", "POST"],
    AllowCredentials = true
});
```

- `AddCarcassHttp` binds the `Carcass:Http` configuration section, validates options, and registers the middleware dependencies.
- `AddCarcassCors` registers a named CORS policy, `Carcass` by default.
- `AddCarcassHttpUserIdentityProvider` and `AddCarcassHttpUserIdAccessor` register the optional claims-based user identifier provider.
- `UseCarcassHttp` adds forwarded headers, response compression, correlation, security headers, telemetry, exception handling, rate limiting, and output cache middleware.
- `MapCarcassHealthChecks` maps the configured health check path when health checks are enabled.

## Configuration

The `Carcass:Http` section supports the following options.

| Option                                 | Default                                    | Purpose                                                                          |
| -------------------------------------- | ------------------------------------------ | -------------------------------------------------------------------------------- |
| `CorrelationHeaderName`                | `X-Correlation-Id`                         | Correlation request and response header.                                         |
| `MaxCorrelationIdLength`               | `128`                                      | Maximum accepted correlation identifier length.                                  |
| `GenerateCorrelationIdWhenMissing`     | `true`                                     | Generates a correlation identifier when the incoming value is missing or unsafe. |
| `EnableSecurityHeaders`                | `true`                                     | Adds security headers.                                                           |
| `ContentTypeOptionsHeaderValue`        | `nosniff`                                  | `X-Content-Type-Options` value.                                                  |
| `FrameOptionsHeaderValue`              | `DENY`                                     | `X-Frame-Options` value.                                                         |
| `ReferrerPolicyHeaderValue`            | `no-referrer`                              | `Referrer-Policy` value.                                                         |
| `ContentSecurityPolicyHeaderValue`     | `null`                                     | Optional `Content-Security-Policy` value.                                        |
| `PermissionsPolicyHeaderValue`         | `camera=(), microphone=(), geolocation=()` | `Permissions-Policy` value.                                                      |
| `EnableStrictTransportSecurity`        | `true`                                     | Adds HSTS for HTTPS requests.                                                    |
| `StrictTransportSecurityMaxAgeSeconds` | `31536000`                                 | HSTS max age.                                                                    |
| `ForwardedHeaders`                     | `None`                                     | Forwarded headers processing mode.                                               |
| `EnableRateLimiting`                   | `true`                                     | Enables global rate limiting.                                                    |
| `RateLimitPermitLimit`                 | `100`                                      | Permits per rate limit window.                                                   |
| `RateLimitWindowSeconds`               | `60`                                       | Rate limit window in seconds.                                                    |
| `EnableHealthChecks`                   | `true`                                     | Registers health check services.                                                 |
| `HealthCheckPath`                      | `/health`                                  | Health check endpoint path.                                                      |
| `EnableOutputCache`                    | `true`                                     | Registers output cache services.                                                 |
| `EnableResponseCompression`            | `true`                                     | Enables response compression.                                                    |
| `EnableTelemetry`                      | `true`                                     | Enriches the current activity with HTTP, tenant, user, and correlation tags.     |
| `IncludeExceptionDetails`              | `false`                                    | Includes exception messages and types in problem responses.                      |

## ProblemDetails and Results

`CarcassProblemDetailsFactory` maps exceptions and validation failures to deterministic status codes.

- `ValidationException` and `ArgumentException` map to 400.
- `UnauthorizedAccessException` maps to 403.
- `KeyNotFoundException` and `FileNotFoundException` map to 404.
- `OperationCanceledException` and `TimeoutException` map to 408.
- `NotImplementedException` maps to 501.
- Other exceptions map to 500.

`Result<T>.ToHttpResult()` writes successful payloads as JSON and failed results as `application/problem+json`.

`ExceptionHandlingMiddleware` writes problem details for unhandled exceptions and preserves `traceId` and `correlationId` extension values.

## Identity and Claims

- `HttpUserIdentityProvider` resolves the current user identifier from configured claims.
- `HttpUserIdAccessor` and `HttpCorrelationIdAccessor` are scoped and safe to resolve per request.
- `ClaimsPrincipalExtensions.HasClaim`, `HasPermission`, and `GetPermissions` support exact, wildcard, and scope-based permission checks.
- `ClaimExtensions.TryGetClaim` and `TryGetClaims` provide safe claim lookups.

## Limitations

- Carcass does not bundle an authentication provider. It integrates with ASP.NET Core authentication and claims.
- CORS registration requires at least one allowed origin.
- Rate limiting uses the default in-memory partition by remote IP address. Use a distributed limiter for multi-instance deployments.
- OpenAPI document generation is provided by `Carcass.OpenApi`, not this package.

## Related Packages

- [Carcass.OpenApi](../Carcass.OpenApi/README.md)
- [Carcass.Logging](../Carcass.Logging/README.md)
- [Carcass.Multitenancy.AspNetCore](../Multitenancy/Carcass.Multitenancy.AspNetCore/README.md)
- [Packages and Dependency Injection](../../docs/packages.md)
