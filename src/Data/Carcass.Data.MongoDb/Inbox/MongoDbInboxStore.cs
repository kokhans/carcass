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

namespace Carcass.Data.MongoDb.Inbox;

/// <summary>
///     MongoDB inbox store for idempotent message handling.
/// </summary>
public sealed class MongoDbInboxStore : IInboxStore
{
    private const string CollectionName = "carcass_inbox";
    private readonly IMongoDbSession _mongoDbSession;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    ///     Creates a MongoDB inbox store.
    /// </summary>
    /// <param name="mongoDbSession">The MongoDB session.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    public MongoDbInboxStore(IMongoDbSession mongoDbSession, TimeProvider? timeProvider = null)
    {
        ArgumentVerifier.NotNull(mongoDbSession);

        _mongoDbSession = mongoDbSession;
        _timeProvider = timeProvider ?? TimeProvider.System;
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

        IList<InboxDocument> existing = await QueryMessageAsync(messageId, cancellationToken);
        if (existing.Count > 0)
        {
            CarcassDataTelemetry.InboxDuplicates.Add(1);
            return false;
        }

        await _mongoDbSession.CreateAsync(
            CollectionName,
            new InboxDocument
            {
                Id = ObjectId.GenerateNewId(),
                MessageId = messageId,
                TenantId = tenantId
            },
            cancellationToken
        );
        return true;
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

    private Task<IList<InboxDocument>> QueryMessageAsync(string messageId, CancellationToken cancellationToken) =>
        _mongoDbSession.QueryAsync<InboxDocument>(
            CollectionName,
            document => document.MessageId == messageId,
            cancellationToken
        );
}