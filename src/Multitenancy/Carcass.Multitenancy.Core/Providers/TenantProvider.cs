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
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Providers.Abstracts;
using Carcass.Multitenancy.Core.ResolutionStrategies.Abstracts;
using Carcass.Multitenancy.Core.Stores.Abstracts;

namespace Carcass.Multitenancy.Core.Providers;

/// <summary>
///     Provides functionality for resolving and retrieving tenant information.
/// </summary>
/// <typeparam name="TTenant">The type of the tenant entity, which must implement the <see cref="ITenant" /> interface.</typeparam>
public sealed class TenantProvider<TTenant> : ITenantProvider<TTenant>
    where TTenant : class, ITenant
{
    /// <summary>
    ///     Strategies used to determine the current tenant's identifier, evaluated in registration order.
    /// </summary>
    private readonly IReadOnlyList<ITenantResolutionStrategy> _tenantResolutionStrategies;

    /// <summary>
    ///     Represents the data store responsible for managing tenant information.
    /// </summary>
    /// <remarks>
    ///     The tenant store provides functionality to load tenant information from a persistent storage,
    ///     ensuring tenant-specific data can be retrieved when needed in a multitenant application.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when the tenant store is not properly initialized.
    /// </exception>
    private readonly ITenantStore<TTenant> _tenantStore;

    /// <summary>
    ///     Provides functionality to resolve and manage tenants using one or more resolution strategies.
    /// </summary>
    /// <param name="tenantResolutionStrategies">
    ///     The strategies used to resolve the tenant identifier, evaluated in order until one returns a value.
    /// </param>
    /// <param name="tenantStore">The store used to load tenant information.</param>
    public TenantProvider(
        IEnumerable<ITenantResolutionStrategy> tenantResolutionStrategies,
        ITenantStore<TTenant> tenantStore
    )
    {
        ArgumentVerifier.NotNull(tenantResolutionStrategies, nameof(tenantResolutionStrategies));
        ArgumentVerifier.NotNull(tenantStore, nameof(tenantStore));

        List<ITenantResolutionStrategy> strategies = tenantResolutionStrategies.ToList();
        if (strategies.Count == 0)
            throw new ArgumentException("At least one tenant resolution strategy is required.", nameof(tenantResolutionStrategies));
        if (strategies.Any(s => s is null))
            throw new ArgumentException("Tenant resolution strategies cannot contain null.", nameof(tenantResolutionStrategies));

        _tenantResolutionStrategies = strategies;
        _tenantStore = tenantStore;
    }

    /// <summary>
    ///     Provides functionality to resolve and manage tenants using a single resolution strategy.
    /// </summary>
    /// <param name="tenantResolutionStrategy">The strategy used to resolve the tenant identifier.</param>
    /// <param name="tenantStore">The store used to load tenant information.</param>
    public TenantProvider(ITenantResolutionStrategy tenantResolutionStrategy, ITenantStore<TTenant> tenantStore)
        : this([tenantResolutionStrategy], tenantStore)
    {
        ArgumentVerifier.NotNull(tenantResolutionStrategy, nameof(tenantResolutionStrategy));
    }

    /// <summary>
    ///     Asynchronously retrieves the current tenant instance by evaluating resolution strategies in order.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    ///     The tenant instance of type <typeparamref name="TTenant" /> if successfully resolved and loaded; otherwise,
    ///     <c>null</c>.
    /// </returns>
    /// <exception cref="OperationCanceledException">Thrown if the operation is canceled.</exception>
    /// <exception cref="Exception">
    ///     May throw exceptions related to tenant resolution or storage access failures.
    /// </exception>
    public async Task<TTenant?> GetTenantAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (ITenantResolutionStrategy strategy in _tenantResolutionStrategies)
        {
            string? tenantId = await strategy.GetTenantIdAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(tenantId))
                return await _tenantStore.LoadTenantAsync(tenantId, cancellationToken);
        }

        return null;
    }
}