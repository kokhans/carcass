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
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Carcass.Data.Core.HealthChecks;

/// <summary>
///     Verifies outbox reachability and reports backlog thresholds.
/// </summary>
public sealed class OutboxHealthCheck : IHealthCheck
{
    private readonly IOutboxStore _outboxStore;
    private readonly TimeProvider _timeProvider;
    private readonly int _warningThreshold;
    private readonly int _failureThreshold;

    /// <summary>
    ///     Creates an outbox health check.
    /// </summary>
    /// <param name="outboxStore">The outbox store to inspect.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    /// <param name="warningThreshold">The pending message count that produces a degraded result.</param>
    /// <param name="failureThreshold">The pending message count that produces an unhealthy result.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="outboxStore" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when thresholds are invalid.</exception>
    public OutboxHealthCheck(
        IOutboxStore outboxStore,
        TimeProvider? timeProvider = null,
        int warningThreshold = 100,
        int failureThreshold = 1000
    )
    {
        ArgumentVerifier.NotNull(outboxStore);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(warningThreshold);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(failureThreshold);
        if (failureThreshold < warningThreshold)
            throw new ArgumentOutOfRangeException(
                nameof(failureThreshold),
                failureThreshold,
                "The failure threshold must be greater than or equal to the warning threshold."
            );

        _outboxStore = outboxStore;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _warningThreshold = warningThreshold;
        _failureThreshold = failureThreshold;
    }

    /// <summary>
    ///     Checks outbox reachability and pending backlog.
    /// </summary>
    /// <param name="context">The health check context.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The health check result.</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            IReadOnlyList<OutboxMessage> pending = await _outboxStore.GetPendingAsync(
                _failureThreshold,
                _timeProvider.GetUtcNow().UtcDateTime,
                cancellationToken
            );
            Dictionary<string, object> data = new()
            {
                ["pending"] = pending.Count,
                ["warningThreshold"] = _warningThreshold,
                ["failureThreshold"] = _failureThreshold
            };
            if (pending.Count >= _failureThreshold)
                return HealthCheckResult.Unhealthy("Outbox backlog reached the failure threshold.", data: data);
            if (pending.Count >= _warningThreshold)
                return HealthCheckResult.Degraded("Outbox backlog reached the warning threshold.", data: data);

            return HealthCheckResult.Healthy("Outbox is reachable.", data);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Outbox health check failed.", exception);
        }
    }
}