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

namespace Carcass.Data.Core.EventSourcing.Snapshotting;

/// <summary>
///     Defines when event-sourced aggregates write snapshots.
/// </summary>
public enum SnapshotPolicyKind
{
    /// <summary>
    ///     Disables snapshot loading and writing.
    /// </summary>
    Disabled,

    /// <summary>
    ///     Writes snapshots only through explicit repository calls.
    /// </summary>
    Explicit,

    /// <summary>
    ///     Writes a snapshot after every aggregate save that appends events.
    /// </summary>
    Always,

    /// <summary>
    ///     Writes snapshots at a fixed event interval.
    /// </summary>
    Interval
}

/// <summary>
///     Configures snapshot behavior for event-sourced aggregate repositories.
/// </summary>
public sealed class SnapshotPolicy
{
    private SnapshotPolicy(SnapshotPolicyKind kind, int interval)
    {
        Kind = kind;
        Interval = interval;
    }

    /// <summary>
    ///     Gets the snapshot policy kind.
    /// </summary>
    public SnapshotPolicyKind Kind { get; }

    /// <summary>
    ///     Gets the event interval used by the interval policy.
    /// </summary>
    public int Interval { get; }

    /// <summary>
    ///     Gets a policy that disables snapshots.
    /// </summary>
    public static SnapshotPolicy Disabled { get; } = new(SnapshotPolicyKind.Disabled, 0);

    /// <summary>
    ///     Gets a policy that writes snapshots only on explicit repository calls.
    /// </summary>
    public static SnapshotPolicy Explicit { get; } = new(SnapshotPolicyKind.Explicit, 0);

    /// <summary>
    ///     Gets a policy that writes a snapshot after every save with events.
    /// </summary>
    public static SnapshotPolicy Always { get; } = new(SnapshotPolicyKind.Always, 1);

    /// <summary>
    ///     Creates a policy that writes a snapshot at a fixed event interval.
    /// </summary>
    /// <param name="interval">The positive event interval.</param>
    /// <returns>The interval policy.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="interval" /> is not positive.</exception>
    public static SnapshotPolicy Every(int interval)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(interval);

        return new SnapshotPolicy(SnapshotPolicyKind.Interval, interval);
    }

    /// <summary>
    ///     Determines whether a snapshot should be written for an aggregate save.
    /// </summary>
    /// <param name="aggregateVersion">The aggregate version after appending events.</param>
    /// <param name="pendingEventCount">The number of events appended by the save.</param>
    /// <returns><c>true</c> when the policy requests a snapshot; otherwise, <c>false</c>.</returns>
    public bool ShouldCreateSnapshot(long aggregateVersion, int pendingEventCount)
    {
        if (pendingEventCount <= 0)
            return false;

        return Kind switch
        {
            SnapshotPolicyKind.Always => true,
            SnapshotPolicyKind.Interval => aggregateVersion >= 0 &&
                                           ((aggregateVersion + 1) % Interval == 0 || pendingEventCount >= Interval),
            _ => false
        };
    }
}