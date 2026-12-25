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

using System.Collections.Concurrent;
using Carcass.Core;
using Carcass.SignalR.Connections.Abstracts;

namespace Carcass.SignalR.Connections;

/// <summary>
///     Thread-safe in-memory SignalR connection tracker.
/// </summary>
public sealed class HubConnectionTracker : IHubConnectionTracker
{
    private readonly ConcurrentDictionary<string, HubConnectionInfo> _connections = new(StringComparer.Ordinal);

    /// <summary>
    ///     Registers a connection.
    /// </summary>
    /// <param name="connection">The connection information.</param>
    public void Register(HubConnectionInfo connection)
    {
        ArgumentVerifier.NotNull(connection, nameof(connection));
        if (string.IsNullOrWhiteSpace(connection.ConnectionId))
            throw new ArgumentException("Connection identifier cannot be empty.", nameof(connection));

        _connections[connection.ConnectionId] = connection;
    }

    /// <summary>
    ///     Unregisters a connection.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    public void Unregister(string connectionId)
    {
        if (!string.IsNullOrWhiteSpace(connectionId))
            _connections.TryRemove(connectionId, out _);
    }

    /// <summary>
    ///     Gets a tracked connection.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <returns>The connection information, or null.</returns>
    public HubConnectionInfo? Get(string connectionId) =>
        !string.IsNullOrWhiteSpace(connectionId) && _connections.TryGetValue(connectionId, out HubConnectionInfo? info)
            ? info
            : null;

    /// <summary>
    ///     Gets tracked connections optionally filtered by tenant.
    /// </summary>
    /// <param name="tenantId">The optional tenant identifier.</param>
    /// <returns>The tracked connections.</returns>
    public IReadOnlyCollection<HubConnectionInfo> GetConnections(string? tenantId = null) =>
        _connections.Values
            .Where(connection => tenantId is null ||
                                 string.Equals(connection.TenantId, tenantId, StringComparison.Ordinal))
            .ToArray();

    /// <summary>
    ///     Updates authentication metadata on an existing connection.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <param name="userId">The refreshed user identifier.</param>
    /// <param name="tenantId">The refreshed tenant identifier.</param>
    public void UpdateAuthentication(string connectionId, string? userId, string? tenantId)
    {
        if (_connections.TryGetValue(connectionId, out HubConnectionInfo? connection))
        {
            connection.UserId = userId;
            if (!string.IsNullOrWhiteSpace(tenantId))
                connection.TenantId = tenantId;
        }
    }

    /// <summary>
    ///     Records that a connection joined a group.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <param name="groupName">The scoped group name.</param>
    public void AddToGroup(string connectionId, string groupName)
    {
        if (_connections.TryGetValue(connectionId, out HubConnectionInfo? connection))
        {
            lock (connection.GroupsInternal)
                connection.GroupsInternal[groupName] = 0;
        }
    }

    /// <summary>
    ///     Records that a connection left a group.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <param name="groupName">The scoped group name.</param>
    public void RemoveFromGroup(string connectionId, string groupName)
    {
        if (_connections.TryGetValue(connectionId, out HubConnectionInfo? connection))
        {
            lock (connection.GroupsInternal)
                connection.GroupsInternal.Remove(groupName);
        }
    }

    /// <summary>
    ///     Determines whether a connection belongs to a tenant.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <returns><c>true</c> when the connection belongs to the tenant.</returns>
    public bool IsInTenant(string connectionId, string tenantId) =>
        _connections.TryGetValue(connectionId, out HubConnectionInfo? connection) &&
        string.Equals(connection.TenantId, tenantId, StringComparison.Ordinal);
}