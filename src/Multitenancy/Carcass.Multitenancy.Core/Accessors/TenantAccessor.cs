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
using Carcass.Multitenancy.Core.Accessors.Abstracts;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;

namespace Carcass.Multitenancy.Core.Accessors;

/// <summary>
///     Stores the current tenant in an ambient asynchronous scope.
/// </summary>
/// <typeparam name="TTenant">The tenant type.</typeparam>
public sealed class TenantAccessor<TTenant> : ITenantAccessor<TTenant>, ITenantScopeFactory<TTenant>
    where TTenant : class, ITenant
{
    private readonly AsyncLocal<TTenant?> _currentTenant = new();

    /// <summary>
    ///     Gets the ambient tenant identifier, or null when no tenant scope is active.
    /// </summary>
    /// <returns>The current tenant identifier, or null.</returns>
    public string? TryGetTenantId() => TryGetTenant()?.Id;

    /// <summary>
    ///     Gets the ambient tenant, or null when no tenant scope is active.
    /// </summary>
    /// <returns>The current tenant, or null.</returns>
    public TTenant? TryGetTenant() => _currentTenant.Value;

    /// <summary>
    ///     Begins an ambient tenant scope and restores the previous tenant on disposal.
    /// </summary>
    /// <param name="tenant">The tenant for the scope.</param>
    /// <returns>A scope that restores the previous tenant when disposed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tenant" /> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the tenant identifier is empty.</exception>
    public ITenantScope BeginScope(TTenant tenant)
    {
        ArgumentVerifier.NotNull(tenant, nameof(tenant));
        if (string.IsNullOrWhiteSpace(tenant.Id))
            throw new ArgumentException("Tenant identifier cannot be empty.", nameof(tenant));

        TTenant? previousTenant = _currentTenant.Value;
        _currentTenant.Value = tenant;
        return new Scope(this, previousTenant);
    }

    private sealed class Scope(TenantAccessor<TTenant> accessor, TTenant? previousTenant) : ITenantScope
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            accessor._currentTenant.Value = previousTenant;
        }
    }
}