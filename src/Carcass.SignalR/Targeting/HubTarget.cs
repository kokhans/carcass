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

namespace Carcass.SignalR.Targeting;

/// <summary>
///     Describes a SignalR publication target.
/// </summary>
public sealed class HubTarget
{
    private HubTarget(
        HubTargetKind kind,
        string? groupName = null,
        string? userId = null,
        string? connectionId = null,
        IReadOnlyCollection<string>? connectionIds = null
    )
    {
        Kind = kind;
        GroupName = groupName;
        UserId = userId;
        ConnectionId = connectionId;
        ConnectionIds = connectionIds ?? [];
    }

    /// <summary>
    ///     Gets the target kind.
    /// </summary>
    public HubTargetKind Kind { get; }

    /// <summary>
    ///     Gets the optional group name.
    /// </summary>
    public string? GroupName { get; }

    /// <summary>
    ///     Gets the optional user identifier.
    /// </summary>
    public string? UserId { get; }

    /// <summary>
    ///     Gets the optional connection identifier.
    /// </summary>
    public string? ConnectionId { get; }

    /// <summary>
    ///     Gets the optional connection identifiers.
    /// </summary>
    public IReadOnlyCollection<string> ConnectionIds { get; }

    /// <summary>
    ///     Targets all connections in the current tenant.
    /// </summary>
    /// <returns>The target.</returns>
    public static HubTarget All() => new(HubTargetKind.All);

    /// <summary>
    ///     Targets a tenant-scoped group.
    /// </summary>
    /// <param name="groupName">The group name.</param>
    /// <returns>The target.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="groupName" /> is empty.</exception>
    public static HubTarget Group(string groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName))
            throw new ArgumentException("Group name cannot be empty.", nameof(groupName));

        return new HubTarget(HubTargetKind.Group, groupName: groupName);
    }

    /// <summary>
    ///     Targets a tenant-scoped user.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The target.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="userId" /> is empty.</exception>
    public static HubTarget User(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User identifier cannot be empty.", nameof(userId));

        return new HubTarget(HubTargetKind.User, userId: userId);
    }

    /// <summary>
    ///     Targets a single connection.
    /// </summary>
    /// <param name="connectionId">The connection identifier.</param>
    /// <returns>The target.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="connectionId" /> is empty.</exception>
    public static HubTarget Connection(string connectionId)
    {
        if (string.IsNullOrWhiteSpace(connectionId))
            throw new ArgumentException("Connection identifier cannot be empty.", nameof(connectionId));

        return new HubTarget(HubTargetKind.Connection, connectionId: connectionId);
    }

    /// <summary>
    ///     Targets a set of connections.
    /// </summary>
    /// <param name="connectionIds">The connection identifiers.</param>
    /// <returns>The target.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="connectionIds" /> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the set is empty or contains blank values.</exception>
    public static HubTarget Connections(IEnumerable<string> connectionIds)
    {
        ArgumentVerifier.NotNull(connectionIds, nameof(connectionIds));

        string[] ids = connectionIds.Distinct(StringComparer.Ordinal).ToArray();
        if (ids.Length == 0)
            throw new ArgumentException("At least one connection identifier is required.", nameof(connectionIds));
        if (ids.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Connection identifiers cannot be empty.", nameof(connectionIds));

        return new HubTarget(HubTargetKind.Connections, connectionIds: ids);
    }

    /// <summary>
    ///     Targets all tenant connections except one connection.
    /// </summary>
    /// <param name="connectionId">The excluded connection identifier.</param>
    /// <returns>The target.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="connectionId" /> is empty.</exception>
    public static HubTarget ExcludeConnection(string connectionId)
    {
        if (string.IsNullOrWhiteSpace(connectionId))
            throw new ArgumentException("Connection identifier cannot be empty.", nameof(connectionId));

        return new HubTarget(HubTargetKind.ExcludeConnection, connectionId: connectionId);
    }
}