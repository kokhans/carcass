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
using Carcass.SignalR.Targeting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Carcass.SignalR.Providers;

/// <summary>
///     Resolves tenant-scoped SignalR user identifiers.
/// </summary>
public sealed class TenantHubUserIdProvider : IUserIdProvider
{
    private readonly DefaultUserIdProvider _defaultProvider = new();

    /// <summary>
    ///     Gets the tenant-scoped user identifier for a connection.
    /// </summary>
    /// <param name="connection">The connection context.</param>
    /// <returns>The scoped user identifier, or null when unauthenticated.</returns>
    public string? GetUserId(HubConnectionContext connection)
    {
        string? userId = _defaultProvider.GetUserId(connection);
        if (string.IsNullOrWhiteSpace(userId))
            return null;

        string? tenantId = connection.GetHttpContext()?.RequestServices
            .GetService<ITenantIdAccessor>()
            ?.TryGetTenantId();
        return string.IsNullOrWhiteSpace(tenantId) ? userId : TenantGroups.ScopeUser(tenantId, userId);
    }
}