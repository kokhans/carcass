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
using Microsoft.EntityFrameworkCore;

namespace Carcass.Data.EntityFrameworkCore.Outbox;

/// <summary>
///     Entity Framework Core outbox store.
/// </summary>
/// <typeparam name="TDbContext">The DbContext type.</typeparam>
public sealed class EntityFrameworkCoreOutboxStore<TDbContext> : IOutboxStore where TDbContext : DbContext
{
    private readonly TDbContext _dbContext;

    /// <summary>
    ///     Creates an Entity Framework Core outbox store.
    /// </summary>
    /// <param name="dbContext">The DbContext.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dbContext" /> is null.</exception>
    public EntityFrameworkCoreOutboxStore(TDbContext dbContext)
    {
        ArgumentVerifier.NotNull(dbContext, nameof(dbContext));

        _dbContext = dbContext;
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

        DbSet<OutboxRecord> records = _dbContext.Set<OutboxRecord>();
        bool duplicate = await records.AsNoTracking().AnyAsync(
            record => record.Id == message.Id ||
                      (message.IdempotencyKey != null && record.IdempotencyKey == message.IdempotencyKey),
            cancellationToken
        );
        if (duplicate)
            return;

        records.Add(ToRecord(message));
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(records.Local.Single(record => record.Id == message.Id)).State = EntityState.Detached;
        }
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

        return await _dbContext.Set<OutboxRecord>()
            .AsNoTracking()
            .Where(record => record.ProcessedAt == null &&
                             (record.NextAttemptAt == null || record.NextAttemptAt <= utcNow))
            .OrderBy(record => record.OccurredAt)
            .Take(batchSize)
            .Select(record => new OutboxMessage
                {
                    Id = record.Id,
                    Type = record.Type,
                    Payload = record.Payload,
                    TenantId = record.TenantId,
                    CorrelationId = record.CorrelationId,
                    IdempotencyKey = record.IdempotencyKey,
                    OccurredAt = record.OccurredAt,
                    ProcessedAt = record.ProcessedAt,
                    Attempts = record.Attempts,
                    LastError = record.LastError,
                    NextAttemptAt = record.NextAttemptAt
                }
            )
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    ///     Marks a message as processed.
    /// </summary>
    /// <param name="id">The message identifier.</param>
    /// <param name="processedAt">The UTC processing timestamp.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task MarkProcessedAsync(Guid id, DateTime processedAt, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        OutboxRecord? record = await _dbContext.Set<OutboxRecord>().FindAsync([id], cancellationToken);
        if (record is null)
            return;

        record.ProcessedAt = processedAt;
        record.LastError = null;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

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
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        OutboxRecord? record = await _dbContext.Set<OutboxRecord>().FindAsync([id], cancellationToken);
        if (record is null)
            return;

        record.Attempts++;
        record.LastError = error;
        record.NextAttemptAt = nextAttemptAt;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static OutboxRecord ToRecord(OutboxMessage message) => new()
    {
        Id = message.Id,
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
    };
}