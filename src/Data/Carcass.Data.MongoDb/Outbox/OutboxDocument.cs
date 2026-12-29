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

using Carcass.Data.MongoDb.Entities.Abstracts;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Carcass.Data.MongoDb.Outbox;

/// <summary>
///     Persists an outbox message in MongoDB.
/// </summary>
public sealed class OutboxDocument : IIdentifiableDocument
{
    /// <summary>
    ///     Gets or sets the document identifier.
    /// </summary>
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public ObjectId Id { get; set; }

    /// <summary>
    ///     Gets or sets the outbox message identifier.
    /// </summary>
    public Guid MessageId { get; set; }

    /// <summary>
    ///     Gets or sets the message type.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets the serialized payload.
    /// </summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets the tenant identifier.
    /// </summary>
    public string? TenantId { get; set; }

    /// <summary>
    ///     Gets or sets the user identifier.
    /// </summary>
    public string? UserId { get; set; }

    /// <summary>
    ///     Gets or sets the correlation identifier.
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    ///     Gets or sets the idempotency key.
    /// </summary>
    public string? IdempotencyKey { get; set; }

    /// <summary>
    ///     Gets or sets the UTC occurrence timestamp.
    /// </summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>
    ///     Gets or sets the UTC processing timestamp.
    /// </summary>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>
    ///     Gets or sets the attempt count.
    /// </summary>
    public int Attempts { get; set; }

    /// <summary>
    ///     Gets or sets the last error.
    /// </summary>
    public string? LastError { get; set; }

    /// <summary>
    ///     Gets or sets the next retry timestamp.
    /// </summary>
    public DateTime? NextAttemptAt { get; set; }

    /// <summary>
    ///     Gets or sets the UTC timestamp when the current processing lease expires.
    /// </summary>
    public DateTime? LockedUntil { get; set; }

    /// <summary>
    ///     Gets or sets the identifier of the processor that owns the current lease.
    /// </summary>
    public string? LockOwner { get; set; }

    /// <summary>
    ///     Gets or sets the UTC timestamp when the message was dead-lettered.
    /// </summary>
    public DateTime? DeadLetteredAt { get; set; }
}