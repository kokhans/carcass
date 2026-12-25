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

namespace Carcass.Multitenancy.Core.ResolutionStrategies;

/// <summary>
///     Evaluates multiple tenant resolution strategies in order and returns the first resolved tenant identifier.
/// </summary>
public sealed class CompositeTenantResolutionStrategy : ITenantResolutionStrategy
{
    private readonly IReadOnlyList<ITenantResolutionStrategy> _strategies;

    /// <summary>
    ///     Initializes a new instance of the <see cref="CompositeTenantResolutionStrategy" /> class.
    /// </summary>
    /// <param name="strategies">The strategies to evaluate in order.</param>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="strategies" /> is empty or contains a null entry.
    /// </exception>
    public CompositeTenantResolutionStrategy(IEnumerable<ITenantResolutionStrategy> strategies)
    {
        ArgumentVerifier.NotNull(strategies, nameof(strategies));

        List<ITenantResolutionStrategy> strategyList = strategies.ToList();
        if (strategyList.Count == 0)
            throw new ArgumentException("At least one tenant resolution strategy is required.", nameof(strategies));
        if (strategyList.Any(strategy => strategy is null))
            throw new ArgumentException("Tenant resolution strategies cannot contain null.", nameof(strategies));

        _strategies = strategyList;
    }

    /// <summary>
    ///     Resolves the tenant identifier using the first strategy that returns a non-empty value.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The resolved tenant identifier, or null when no strategy resolves a value.</returns>
    public async Task<string?> GetTenantIdAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (ITenantResolutionStrategy strategy in _strategies)
        {
            string? tenantId = await strategy.GetTenantIdAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(tenantId))
                return tenantId;
        }

        return null;
    }
}