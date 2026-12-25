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

using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.SignalR.Connections;
using Carcass.SignalR.Connections.Abstracts;
using Carcass.SignalR.Metrics;
using Carcass.SignalR.Targeting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Carcass.SignalR.Hubs;

/// <summary>
///     Base SignalR hub with tenant-scoped connection metadata and lifecycle tracking.
/// </summary>
[Authorize]
public abstract class CarcassHub : Hub
{
    /// <summary>
    ///     Gets the current tenant identifier, when available.
    /// </summary>
    protected string? TenantId =>
        GetHubService<IHubConnectionTracker>()?.Get(Context.ConnectionId)?.TenantId ??
        GetHubService<ITenantIdAccessor>()?.TryGetTenantId();

    /// <inheritdoc />
    public override async Task OnConnectedAsync()
    {
        IServiceProvider? services = GetRequestServices();
        string? tenantId = services?.GetService<ITenantIdAccessor>()?.TryGetTenantId();
        IHubConnectionTracker? tracker = services?.GetService<IHubConnectionTracker>();
        tracker?.Register(
            new HubConnectionInfo
            {
                ConnectionId = Context.ConnectionId,
                TenantId = tenantId,
                UserId = Context.UserIdentifier
            }
        );
        if (!string.IsNullOrWhiteSpace(tenantId))
            await Groups.AddToGroupAsync(Context.ConnectionId, TenantGroups.All(tenantId), Context.ConnectionAborted);

        services?.GetService<IHubMetrics>()?.RecordInvocation(GetType().Name, nameof(OnConnectedAsync));
        await base.OnConnectedAsync();
    }

    /// <inheritdoc />
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        GetHubService<IHubConnectionTracker>()?.Unregister(Context.ConnectionId);
        GetHubService<IHubMetrics>()?.RecordInvocation(GetType().Name, nameof(OnDisconnectedAsync));
        await base.OnDisconnectedAsync(exception);
    }

    /// <inheritdoc />
    public override async Task OnAuthenticationRefreshedAsync()
    {
        IServiceProvider? services = GetRequestServices();
        IHubConnectionTracker? tracker = services?.GetService<IHubConnectionTracker>();
        string? tenantId = services?.GetService<ITenantIdAccessor>()?.TryGetTenantId() ??
                          tracker?.Get(Context.ConnectionId)?.TenantId;
        tracker?.UpdateAuthentication(Context.ConnectionId, Context.UserIdentifier, tenantId);
        await base.OnAuthenticationRefreshedAsync();
    }

    /// <summary>
    ///     Adds the current connection to a tenant-scoped group.
    /// </summary>
    /// <param name="groupName">The unscoped group name.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    protected async Task AddToTenantGroupAsync(string groupName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(groupName))
            throw new ArgumentException("Group name cannot be empty.", nameof(groupName));

        string tenantId = TenantId ?? throw new InvalidOperationException("A tenant context is required to join a group.");
        string scopedGroupName = TenantGroups.ScopeGroup(tenantId, groupName);
        await Groups.AddToGroupAsync(Context.ConnectionId, scopedGroupName, cancellationToken);
        GetHubService<IHubConnectionTracker>()?.AddToGroup(Context.ConnectionId, scopedGroupName);
    }

    /// <summary>
    ///     Removes the current connection from a tenant-scoped group.
    /// </summary>
    /// <param name="groupName">The unscoped group name.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    protected async Task RemoveFromTenantGroupAsync(string groupName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(groupName))
            throw new ArgumentException("Group name cannot be empty.", nameof(groupName));

        string tenantId = TenantId ?? throw new InvalidOperationException("A tenant context is required to leave a group.");
        string scopedGroupName = TenantGroups.ScopeGroup(tenantId, groupName);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, scopedGroupName, cancellationToken);
        GetHubService<IHubConnectionTracker>()?.RemoveFromGroup(Context.ConnectionId, scopedGroupName);
    }

    /// <summary>
    ///     Resolves a service for the current hub connection.
    /// </summary>
    /// <typeparam name="TService">The service type.</typeparam>
    /// <returns>The service, or null when unavailable.</returns>
    protected TService? GetHubService<TService>() where TService : class =>
        GetRequestServices()?.GetService<TService>();

    private IServiceProvider? GetRequestServices() => Context.GetHttpContext()?.RequestServices;
}