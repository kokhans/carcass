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

using System.Diagnostics;
using Carcass.Core;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Microsoft.Extensions.Logging;

namespace Carcass.Logging.Enrichment;

/// <summary>
///     Builds safe logging scopes from ambient correlation, tenant, and user identifiers.
/// </summary>
public sealed class LoggingScopeEnricher(
    ICorrelationIdAccessor? correlationIdAccessor = null,
    ITenantIdAccessor? tenantIdAccessor = null,
    IUserIdAccessor? userIdAccessor = null
)
{
    /// <summary>
    ///     Creates the scope state containing only safe contextual identifiers.
    /// </summary>
    /// <returns>The scope state.</returns>
    public IReadOnlyDictionary<string, object?> CreateScopeState()
    {
        Dictionary<string, object?> state = new(StringComparer.Ordinal);
        Activity? activity = Activity.Current;
        if (activity is not null && activity.TraceId != default)
            state["traceId"] = activity.TraceId.ToString();
        AddIfPresent(state, "correlationId", correlationIdAccessor?.TryGetCorrelationId());
        AddIfPresent(state, "tenantId", tenantIdAccessor?.TryGetTenantId());
        AddIfPresent(state, "userId", userIdAccessor?.TryGetUserId());
        return state;
    }

    /// <summary>
    ///     Begins a logging scope containing safe contextual identifiers.
    /// </summary>
    /// <param name="logger">The logger used to begin the scope.</param>
    /// <returns>The logging scope, or null when the logger does not support scopes.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="logger" /> is null.</exception>
    public IDisposable? BeginScope(ILogger logger)
    {
        ArgumentVerifier.NotNull(logger);

        IReadOnlyDictionary<string, object?> state = CreateScopeState();
        return state.Count == 0 ? null : logger.BeginScope(state);
    }

    private static void AddIfPresent(Dictionary<string, object?> state, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            state[key] = value;
    }
}