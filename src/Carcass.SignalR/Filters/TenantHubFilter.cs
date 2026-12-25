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
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Carcass.Multitenancy.Core.Stores.Abstracts;
using Carcass.SignalR.Connections;
using Carcass.SignalR.Connections.Abstracts;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.SignalR;

namespace Carcass.SignalR.Filters;

/// <summary>
///     Opens an ambient tenant scope around each hub invocation.
/// </summary>
/// <typeparam name="TTenant">The tenant type.</typeparam>
public sealed class TenantHubFilter<TTenant> : IHubFilter where TTenant : class, ITenant
{
    private readonly IHubConnectionTracker _connectionTracker;
    private readonly ITenantStore<TTenant> _tenantStore;
    private readonly ITenantScopeFactory<TTenant> _tenantScopeFactory;

    /// <summary>
    ///     Creates the tenant hub filter.
    /// </summary>
    /// <param name="connectionTracker">The connection tracker.</param>
    /// <param name="tenantStore">The tenant store.</param>
    /// <param name="tenantScopeFactory">The tenant scope factory.</param>
    public TenantHubFilter(
        IHubConnectionTracker connectionTracker,
        ITenantStore<TTenant> tenantStore,
        ITenantScopeFactory<TTenant> tenantScopeFactory
    )
    {
        ArgumentVerifier.NotNull(connectionTracker, nameof(connectionTracker));
        ArgumentVerifier.NotNull(tenantStore, nameof(tenantStore));
        ArgumentVerifier.NotNull(tenantScopeFactory, nameof(tenantScopeFactory));

        _connectionTracker = connectionTracker;
        _tenantStore = tenantStore;
        _tenantScopeFactory = tenantScopeFactory;
    }

    /// <summary>
    ///     Loads the connection tenant and opens its scope for the invocation.
    /// </summary>
    /// <param name="invocationContext">The invocation context.</param>
    /// <param name="next">The next filter or hub method.</param>
    /// <returns>The invocation result.</returns>
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next
    )
    {
        HubConnectionInfo? connection = _connectionTracker.Get(invocationContext.Context.ConnectionId);
        string? tenantId = connection?.TenantId;
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new HubException("Tenant context is required.");

        TTenant? tenant = await _tenantStore.LoadTenantAsync(tenantId, invocationContext.Context.ConnectionAborted);
        if (tenant is null || !tenant.IsActive)
            throw new HubException("Tenant is inactive or not found.");

        using ITenantScope scope = _tenantScopeFactory.BeginScope(tenant);
        return await next(invocationContext);
    }

    /// <summary>
    ///     Invokes the next connected filter.
    /// </summary>
    /// <param name="context">The lifetime context.</param>
    /// <param name="next">The next filter.</param>
    /// <returns>A task representing the operation.</returns>
    public ValueTask OnConnectedAsync(
        HubLifetimeContext context,
        Func<HubLifetimeContext, Task> next
    ) => new(next(context));

    /// <summary>
    ///     Invokes the next disconnected filter.
    /// </summary>
    /// <param name="context">The lifetime context.</param>
    /// <param name="exception">The optional disconnect exception.</param>
    /// <param name="next">The next filter.</param>
    /// <returns>A task representing the operation.</returns>
    public ValueTask OnDisconnectedAsync(
        HubLifetimeContext context,
        Exception? exception,
        Func<HubLifetimeContext, Exception?, Task> next
    ) => new(next(context, exception));
}