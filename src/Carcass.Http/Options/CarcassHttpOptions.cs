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

using Microsoft.AspNetCore.HttpOverrides;

namespace Carcass.Http.Options;

/// <summary>
///     Configures the Carcass HTTP pipeline.
/// </summary>
public sealed class CarcassHttpOptions
{
    /// <summary>
    ///     Gets the configuration section name.
    /// </summary>
    public const string SectionName = "Carcass:Http";

    /// <summary>
    ///     Gets or sets the correlation header name.
    /// </summary>
    public string CorrelationHeaderName { get; set; } = "X-Correlation-Id";

    /// <summary>
    ///     Gets or sets the maximum accepted correlation identifier length.
    /// </summary>
    public int MaxCorrelationIdLength { get; set; } = 128;

    /// <summary>
    ///     Gets or sets a value indicating whether a missing correlation identifier is generated.
    /// </summary>
    public bool GenerateCorrelationIdWhenMissing { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether security response headers are added.
    /// </summary>
    public bool EnableSecurityHeaders { get; set; } = true;

    /// <summary>
    ///     Gets or sets the X-Content-Type-Options value.
    /// </summary>
    public string? ContentTypeOptionsHeaderValue { get; set; } = "nosniff";

    /// <summary>
    ///     Gets or sets the X-Frame-Options value.
    /// </summary>
    public string? FrameOptionsHeaderValue { get; set; } = "DENY";

    /// <summary>
    ///     Gets or sets the Referrer-Policy value.
    /// </summary>
    public string? ReferrerPolicyHeaderValue { get; set; } = "no-referrer";

    /// <summary>
    ///     Gets or sets the optional Content-Security-Policy value.
    /// </summary>
    public string? ContentSecurityPolicyHeaderValue { get; set; }

    /// <summary>
    ///     Gets or sets the optional Permissions-Policy value.
    /// </summary>
    public string? PermissionsPolicyHeaderValue { get; set; } = "camera=(), microphone=(), geolocation=()";

    /// <summary>
    ///     Gets or sets a value indicating whether HSTS is added for HTTPS requests.
    /// </summary>
    public bool EnableStrictTransportSecurity { get; set; } = true;

    /// <summary>
    ///     Gets or sets the HSTS max-age in seconds.
    /// </summary>
    public int StrictTransportSecurityMaxAgeSeconds { get; set; } = 31536000;

    /// <summary>
    ///     Gets or sets forwarded headers processing options. None disables forwarded headers.
    /// </summary>
    public ForwardedHeaders ForwardedHeaders { get; set; } = ForwardedHeaders.None;

    /// <summary>
    ///     Gets or sets a value indicating whether rate limiting is enabled.
    /// </summary>
    public bool EnableRateLimiting { get; set; } = true;

    /// <summary>
    ///     Gets or sets the rate limit permit count per window.
    /// </summary>
    public int RateLimitPermitLimit { get; set; } = 100;

    /// <summary>
    ///     Gets or sets the rate limit window in seconds.
    /// </summary>
    public int RateLimitWindowSeconds { get; set; } = 60;

    /// <summary>
    ///     Gets or sets a value indicating whether health check services are registered.
    /// </summary>
    public bool EnableHealthChecks { get; set; } = true;

    /// <summary>
    ///     Gets or sets the health check path.
    /// </summary>
    public string HealthCheckPath { get; set; } = "/health";

    /// <summary>
    ///     Gets or sets a value indicating whether output cache services are registered.
    /// </summary>
    public bool EnableOutputCache { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether response compression is enabled.
    /// </summary>
    public bool EnableResponseCompression { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether HTTP telemetry tags are enriched.
    /// </summary>
    public bool EnableTelemetry { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether exception details are included in problem responses.
    /// </summary>
    public bool IncludeExceptionDetails { get; set; }
}