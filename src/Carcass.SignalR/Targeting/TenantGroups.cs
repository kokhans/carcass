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

namespace Carcass.SignalR.Targeting;

/// <summary>
///     Builds tenant-scoped SignalR group and user identifiers.
/// </summary>
public static class TenantGroups
{
    /// <summary>
    ///     Gets the tenant-wide all-connections group name.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <returns>The scoped group name.</returns>
    public static string All(string tenantId) => $"carcass:tenant:{Escape(tenantId)}:all";

    /// <summary>
    ///     Gets the scoped group name.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="groupName">The group name.</param>
    /// <returns>The scoped group name.</returns>
    public static string ScopeGroup(string tenantId, string groupName) =>
        $"carcass:tenant:{Escape(tenantId)}:group:{groupName}";

    /// <summary>
    ///     Gets the scoped user identifier.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The scoped user identifier.</returns>
    public static string ScopeUser(string tenantId, string userId) =>
        $"carcass:tenant:{Escape(tenantId)}:user:{userId}";

    private static string Escape(string tenantId) => Uri.EscapeDataString(tenantId);
}