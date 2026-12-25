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
using Carcass.Data.MongoDb.Sessions.Abstracts;
using MongoDB.Bson;

namespace Carcass.Data.MongoDb.Outbox;

/// <summary>
///     MongoDB outbox store.
/// </summary>
public sealed class MongoDbOutboxStore : IOutboxStore
{
    private const string CollectionName = "carcass_outbox";
    private readonly IMongoDbSession _mongoDbSession;

    /// <summary>
    ///     Creates a MongoDB outbox store.
    /// </summary>
    /// <param name="mongoDbSession">The MongoDB session.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="mongoDbSession" /> is null.</exception>
    public MongoDbOutboxStore(IMongoDbSession mongoDbSession)
    {
        ArgumentVerifier.NotNull(mongoDbSession, nameof(mongoDbSession));

        _mongoDbSession = mongoDbSession;
    }

    /// <summary>
    ///     Adds an outbox message.
    /// </summary>
    /// <param name="message">The message to add.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(message, nameof(message));

        await _mongoDbSession.CreateAsync(
            CollectionName,
            new OutboxDocument
            {
                Id = ObjectId.GenerateNewId(),
                MessageId = message.Id,
                Type = message.Type,
                Payload = message.Payload,
                TenantId = message.TenantId,
                CorrelationId = message.CorrelationId,
                IdempotencyKey = message.IdempotencyKey,
                OccurredAt = message.OccurredAt,
                ProcessedAt = message.ProcessedAt,
                Attempts = message.Attempts,
                LastError = message.LastError,
                NextAttemptAt = message.NextAttemptAt
            },
            cancellationToken
        );
    }

    /// <summary>
    ///     Gets pending messages ordered by occurrence time.
    /// </summary>
    /// <param name="batchSize">The maximum batch size.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Pending messages.</returns>
    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(
        int batchSize,
        DateTime utcNow,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        IList<OutboxDocument> documents = await _mongoDbSession.QueryAsync<OutboxDocument>(
            CollectionName,
            document => document.ProcessedAt == null &&
                        (document.NextAttemptAt == null || document.NextAttemptAt <= utcNow),
            cancellationToken
        );
        return documents
            .OrderBy(document => document.OccurredAt)
            .Take(batchSize)
            .Select(document => new OutboxMessage
            {
                Id = document.MessageId,
                Type = document.Type,
                Payload = document.Payload,
                TenantId = document.TenantId,
                CorrelationId = document.CorrelationId,
                IdempotencyKey = document.IdempotencyKey,
                OccurredAt = document.OccurredAt,
                ProcessedAt = document.ProcessedAt,
                Attempts = document.Attempts,
                LastError = document.LastError,
                NextAttemptAt = document.NextAttemptAt
            })
            .ToArray();
    }

    /// <summary>
    ///     Marks a message as processed.
    /// </summary>
    /// <param name="id">The message identifier.</param>
    /// <param name="processedAt">The UTC processing timestamp.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task MarkProcessedAsync(Guid id, DateTime processedAt, CancellationToken cancellationToken = default) =>
        await UpdateMessageAsync(
            id,
            document =>
            {
                document.ProcessedAt = processedAt;
                document.LastError = null;
            },
            cancellationToken
        );

    /// <summary>
    ///     Marks a message as failed and schedules a retry.
    /// </summary>
    /// <param name="id">The message identifier.</param>
    /// <param name="error">The error message.</param>
    /// <param name="nextAttemptAt">The next UTC retry timestamp.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task MarkFailedAsync(
        Guid id,
        string error,
        DateTime nextAttemptAt,
        CancellationToken cancellationToken = default
    ) => await UpdateMessageAsync(
        id,
        document =>
        {
            document.Attempts++;
            document.LastError = error;
            document.NextAttemptAt = nextAttemptAt;
        },
        cancellationToken
    );

    private async Task UpdateMessageAsync(
        Guid id,
        Action<OutboxDocument> update,
        CancellationToken cancellationToken
    )
    {
        IList<OutboxDocument> documents = await _mongoDbSession.QueryAsync<OutboxDocument>(
            CollectionName,
            document => document.MessageId == id,
            cancellationToken
        );
        OutboxDocument? document = documents.SingleOrDefault();
        if (document is null)
            return;

        update(document);
        await _mongoDbSession.UpdateAsync(CollectionName, document, cancellationToken);
    }
}