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
using Carcass.Multitenancy.Core.ResolutionStrategies.Abstracts;
using Microsoft.AspNetCore.Http;

namespace Carcass.Multitenancy.AspNetCore.ResolutionStrategies;

/// <summary>
///     Resolves a tenant identifier from a request header.
/// </summary>
public sealed class HeaderTenantResolutionStrategy : ITenantResolutionStrategy
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly string _headerName;

    /// <summary>
    ///     Initializes a new instance of the <see cref="HeaderTenantResolutionStrategy" /> class.
    /// </summary>
    /// <param name="httpContextAccessor">The HTTP context accessor.</param>
    /// <param name="headerName">The request header that contains the tenant identifier.</param>
    public HeaderTenantResolutionStrategy(
        IHttpContextAccessor httpContextAccessor,
        string headerName = "X-Tenant-Id"
    )
    {
        ArgumentVerifier.NotNull(httpContextAccessor, nameof(httpContextAccessor));
        ArgumentVerifier.NotNull(headerName, nameof(headerName));

        _httpContextAccessor = httpContextAccessor;
        _headerName = headerName;
    }

    /// <summary>
    ///     Resolves the tenant identifier from the configured header.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The header value, or null when missing or whitespace.</returns>
    public Task<string?> GetTenantIdAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string? value = _httpContextAccessor.HttpContext?.Request.Headers[_headerName].ToString();

        return Task.FromResult(string.IsNullOrWhiteSpace(value) ? null : value);
    }
}