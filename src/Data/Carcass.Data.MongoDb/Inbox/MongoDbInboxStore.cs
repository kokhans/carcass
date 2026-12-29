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
using Carcass.Data.Core.Diagnostics;
using Carcass.Data.Core.Inbox.Abstracts;
using Carcass.Data.MongoDb.Sessions.Abstracts;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Carcass.Data.MongoDb.Inbox;

/// <summary>
///     MongoDB inbox store for idempotent message handling.
/// </summary>
public sealed class MongoDbInboxStore : IInboxStore
{
    private const string CollectionName = "carcass_inbox";
    private static readonly TimeSpan DefaultClaimDuration = TimeSpan.FromMinutes(5);
    private readonly IMongoDbSession _mongoDbSession;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _claimDuration;

    /// <summary>
    ///     Creates a MongoDB inbox store.
    /// </summary>
    /// <param name="mongoDbSession">The MongoDB session.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    /// <param name="claimDuration">The optional processing claim duration.</param>
    public MongoDbInboxStore(
        IMongoDbSession mongoDbSession,
        TimeProvider? timeProvider = null,
        TimeSpan? claimDuration = null
    )
    {
        ArgumentVerifier.NotNull(mongoDbSession);
        TimeSpan resolvedClaimDuration = claimDuration ?? DefaultClaimDuration;
        if (resolvedClaimDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(claimDuration), "Claim duration must be positive.");

        _mongoDbSession = mongoDbSession;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _claimDuration = resolvedClaimDuration;
    }

    /// <summary>
    ///     Attempts to begin processing a message.
    /// </summary>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="tenantId">The optional tenant identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns><c>true</c> when the message has not been processed; otherwise, false.</returns>
    public async Task<bool> TryBeginProcessingAsync(
        string messageId,
        string? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(messageId))
            throw new ArgumentException("Message identifier cannot be empty.", nameof(messageId));

        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        DateTime lockedUntil = utcNow.Add(_claimDuration);
        IList<InboxDocument> existing = await QueryMessageAsync(messageId, cancellationToken);
        if (existing.Count > 0)
        {
            if (existing.Any(document => document.ProcessedAt is not null) ||
                existing.Any(document => document.LockedUntil is not null && document.LockedUntil > utcNow))
            {
                CarcassDataTelemetry.InboxDuplicates.Add(1);
                return false;
            }

            InboxDocument document = existing[0];
            InboxDocument claimed = CloneForClaim(document, tenantId, lockedUntil);
            bool replaced = await _mongoDbSession.TryReplaceAsync(
                CollectionName,
                candidate => candidate.Id == document.Id &&
                             candidate.ProcessedAt == null &&
                             (candidate.LockedUntil == null || candidate.LockedUntil <= utcNow),
                claimed,
                cancellationToken
            );
            if (!replaced)
            {
                CarcassDataTelemetry.InboxDuplicates.Add(1);
                return false;
            }

            return true;
        }

        try
        {
            await _mongoDbSession.CreateAsync(
                CollectionName,
                new InboxDocument
                {
                    Id = ObjectId.GenerateNewId(),
                    MessageId = messageId,
                    TenantId = tenantId,
                    LockedUntil = lockedUntil
                },
                cancellationToken
            );
            return true;
        }
        catch (MongoWriteException exception) when (exception.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            IList<InboxDocument> concurrent = await QueryMessageAsync(messageId, cancellationToken);
            if (concurrent.Count == 0)
                throw;
            CarcassDataTelemetry.InboxDuplicates.Add(1);
            return false;
        }
    }

    /// <summary>
    ///     Marks a message as processed.
    /// </summary>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task MarkProcessedAsync(string messageId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IList<InboxDocument> documents = await QueryMessageAsync(messageId, cancellationToken);
        InboxDocument? document = documents.SingleOrDefault();
        if (document is null)
            return;

        document.ProcessedAt = _timeProvider.GetUtcNow().UtcDateTime;
        document.LockedUntil = null;
        await _mongoDbSession.UpdateAsync(CollectionName, document, cancellationToken);
        CarcassDataTelemetry.InboxProcessed.Add(1);
    }

    /// <summary>
    ///     Releases a failed message for retry.
    /// </summary>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task MarkFailedAsync(string messageId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IList<InboxDocument> documents = await QueryMessageAsync(messageId, cancellationToken);
        foreach (InboxDocument document in documents)
            await _mongoDbSession.DeleteAsync<InboxDocument>(CollectionName, document.Id, cancellationToken);
    }

    private static InboxDocument CloneForClaim(InboxDocument document, string? tenantId, DateTime lockedUntil) => new()
    {
        Id = document.Id,
        MessageId = document.MessageId,
        TenantId = tenantId,
        ProcessedAt = document.ProcessedAt,
        LockedUntil = lockedUntil
    };

    private Task<IList<InboxDocument>> QueryMessageAsync(string messageId, CancellationToken cancellationToken) =>
        _mongoDbSession.QueryAsync<InboxDocument>(
            CollectionName,
            document => document.MessageId == messageId,
            cancellationToken
        );
}