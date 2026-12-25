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

using Carcass.Data.Core.EventSourcing.Checkpoints.Abstracts;

namespace Carcass.Data.EntityFrameworkCore.Checkpoints;

/// <summary>
///     Persists an event stream checkpoint in Entity Framework Core.
/// </summary>
public sealed class CheckpointRecord : ICheckpoint
{
    /// <summary>
    ///     Gets or sets the consumer group name.
    /// </summary>
    public string GroupName { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets the stream name.
    /// </summary>
    public string StreamName { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets the committed position.
    /// </summary>
    public long CommittedPosition { get; set; }

    /// <summary>
    ///     Gets or sets the tenant identifier.
    /// </summary>
    public string? TenantId { get; set; }
}