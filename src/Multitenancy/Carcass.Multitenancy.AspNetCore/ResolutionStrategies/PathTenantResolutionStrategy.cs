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
///     Resolves a tenant identifier from a path segment following a configured prefix.
/// </summary>
public sealed class PathTenantResolutionStrategy : ITenantResolutionStrategy
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly string _pathPrefix;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PathTenantResolutionStrategy" /> class.
    /// </summary>
    /// <param name="httpContextAccessor">The HTTP context accessor.</param>
    /// <param name="pathPrefix">The path prefix containing the tenant segment, for example <c>/tenants/</c>.</param>
    public PathTenantResolutionStrategy(
        IHttpContextAccessor httpContextAccessor,
        string pathPrefix = "/tenants/"
    )
    {
        ArgumentVerifier.NotNull(httpContextAccessor, nameof(httpContextAccessor));
        ArgumentVerifier.NotNull(pathPrefix, nameof(pathPrefix));

        if (!pathPrefix.StartsWith('/'))
            pathPrefix = "/" + pathPrefix;
        if (!pathPrefix.EndsWith('/'))
            pathPrefix += "/";

        _httpContextAccessor = httpContextAccessor;
        _pathPrefix = pathPrefix;
    }

    /// <summary>
    ///     Resolves the tenant identifier from the request path.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The tenant path segment, or null when not present.</returns>
    public Task<string?> GetTenantIdAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string? path = _httpContextAccessor.HttpContext?.Request.Path.Value;
        if (string.IsNullOrWhiteSpace(path) ||
            !path.StartsWith(_pathPrefix, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult<string?>(null);

        string remainder = path[_pathPrefix.Length..];
        int nextSlashIndex = remainder.IndexOf('/');
        string tenantId = nextSlashIndex >= 0 ? remainder[..nextSlashIndex] : remainder;

        return Task.FromResult(string.IsNullOrWhiteSpace(tenantId) ? null : tenantId);
    }
}