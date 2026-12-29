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

namespace Carcass.SignalR.Messages;

/// <summary>
///     Wraps a SignalR payload with envelope metadata.
/// </summary>
/// <typeparam name="TPayload">The payload type.</typeparam>
public sealed class HubMessageEnvelope<TPayload>
{
    /// <summary>
    ///     Gets or initializes the message identifier.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    ///     Gets or initializes the message type.
    /// </summary>
    public string Type { get; init; } = typeof(TPayload).Name;

    /// <summary>
    ///     Gets or initializes the message version.
    /// </summary>
    public int Version { get; init; } = 1;

    /// <summary>
    ///     Gets or initializes the UTC timestamp.
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>
    ///     Gets or initializes the correlation identifier.
    /// </summary>
    public string? CorrelationId { get; init; }

    /// <summary>
    ///     Gets or initializes the tenant identifier.
    /// </summary>
    public string? TenantId { get; init; }

    /// <summary>
    ///     Gets or initializes the user identifier.
    /// </summary>
    public string? UserId { get; init; }

    /// <summary>
    ///     Gets or initializes the payload.
    /// </summary>
    public required TPayload Payload { get; init; }

    /// <summary>
    ///     Creates a message envelope.
    /// </summary>
    /// <param name="payload">The message payload.</param>
    /// <param name="correlationId">The optional correlation identifier.</param>
    /// <param name="tenantId">The optional tenant identifier.</param>
    /// <param name="userId">The optional user identifier.</param>
    /// <param name="version">The message version.</param>
    /// <returns>The message envelope.</returns>
    public static HubMessageEnvelope<TPayload> Create(
        TPayload payload,
        string? correlationId = null,
        string? tenantId = null,
        string? userId = null,
        int version = 1
    ) => new()
    {
        Payload = payload,
        CorrelationId = correlationId,
        TenantId = tenantId,
        UserId = userId,
        Version = version
    };
}