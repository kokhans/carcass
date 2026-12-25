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

namespace Carcass.Http.Telemetry;

/// <summary>
///     Defines OpenTelemetry semantic attribute names used by the HTTP pipeline.
/// </summary>
public static class CarcassHttpTelemetry
{
    /// <summary>
    ///     The HTTP request method attribute.
    /// </summary>
    public const string HttpRequestMethod = "http.request.method";

    /// <summary>
    ///     The URL path attribute.
    /// </summary>
    public const string UrlPath = "url.path";

    /// <summary>
    ///     The URL scheme attribute.
    /// </summary>
    public const string UrlScheme = "url.scheme";

    /// <summary>
    ///     The HTTP response status code attribute.
    /// </summary>
    public const string HttpResponseStatusCode = "http.response.status_code";

    /// <summary>
    ///     The Carcass correlation identifier attribute.
    /// </summary>
    public const string CorrelationId = "carcass.correlation_id";

    /// <summary>
    ///     The Carcass tenant identifier attribute.
    /// </summary>
    public const string TenantId = "carcass.tenant_id";

    /// <summary>
    ///     The Carcass user identifier attribute.
    /// </summary>
    public const string UserId = "carcass.user_id";
}