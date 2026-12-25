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
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Data.Core.Tenancy.Abstracts;

namespace Carcass.Data.Core.Tenancy;

/// <summary>
///     Resolves and validates tenant data options through a factory.
/// </summary>
public sealed class TenantDataOptionsProvider : ITenantDataOptionsProvider
{
    private readonly Func<string, TenantDataOptions?> _optionsFactory;
    private readonly ITenantIdAccessor? _tenantIdAccessor;

    /// <summary>
    ///     Creates a tenant data options provider.
    /// </summary>
    /// <param name="optionsFactory">The factory that creates options for a tenant.</param>
    /// <param name="tenantIdAccessor">The optional ambient tenant identifier accessor.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="optionsFactory" /> is null.</exception>
    public TenantDataOptionsProvider(
        Func<string, TenantDataOptions?> optionsFactory,
        ITenantIdAccessor? tenantIdAccessor = null
    )
    {
        ArgumentVerifier.NotNull(optionsFactory, nameof(optionsFactory));

        _optionsFactory = optionsFactory;
        _tenantIdAccessor = tenantIdAccessor;
    }

    /// <summary>
    ///     Gets validated data options for the specified tenant.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <returns>The validated options.</returns>
    /// <exception cref="ArgumentException">Thrown when the tenant identifier is empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown when options are missing or invalid.</exception>
    public TenantDataOptions Get(string tenantId)
    {
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new ArgumentException("Tenant identifier cannot be empty.", nameof(tenantId));

        TenantDataOptions options = _optionsFactory(tenantId)
                                    ?? throw new InvalidOperationException(
                                        $"Tenant data options were not configured for tenant '{tenantId}'."
                                    );
        if (!string.Equals(options.TenantId, tenantId, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Tenant data options tenant '{options.TenantId}' does not match requested tenant '{tenantId}'."
            );

        options.Validate();
        return options;
    }

    /// <summary>
    ///     Gets validated data options for the current ambient tenant.
    /// </summary>
    /// <returns>The validated options.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no tenant context is active.</exception>
    public TenantDataOptions GetCurrent()
    {
        string? tenantId = _tenantIdAccessor?.TryGetTenantId();
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new InvalidOperationException("No tenant context is active.");

        return Get(tenantId);
    }
}