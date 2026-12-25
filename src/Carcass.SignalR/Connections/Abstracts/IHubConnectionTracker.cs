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

namespace Carcass.SignalR.Connections.Abstracts;

/// <summary>
///     Tracks active SignalR connections by tenant, user, and group.
/// </summary>
public interface IHubConnectionTracker
{
    /// <summary>
    ///     Registers a connection.
    /// </summary>
    /// <param name="connection">The connection information.</param>
    void Register(HubConnectionInfo connection);

    /// <summary>
    ///     Unregisters a connection.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    void Unregister(string connectionId);

    /// <summary>
    ///     Gets a tracked connection.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <returns>The connection information, or null.</returns>
    HubConnectionInfo? Get(string connectionId);

    /// <summary>
    ///     Gets tracked connections optionally filtered by tenant.
    /// </summary>
    /// <param name="tenantId">The optional tenant identifier.</param>
    /// <returns>The tracked connections.</returns>
    IReadOnlyCollection<HubConnectionInfo> GetConnections(string? tenantId = null);

    /// <summary>
    ///     Updates authentication metadata on an existing connection.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <param name="userId">The refreshed user identifier.</param>
    /// <param name="tenantId">The refreshed tenant identifier.</param>
    void UpdateAuthentication(string connectionId, string? userId, string? tenantId);

    /// <summary>
    ///     Records that a connection joined a group.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <param name="groupName">The scoped group name.</param>
    void AddToGroup(string connectionId, string groupName);

    /// <summary>
    ///     Records that a connection left a group.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <param name="groupName">The scoped group name.</param>
    void RemoveFromGroup(string connectionId, string groupName);

    /// <summary>
    ///     Determines whether a connection belongs to a tenant.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <returns><c>true</c> when the connection belongs to the tenant.</returns>
    bool IsInTenant(string connectionId, string tenantId);
}