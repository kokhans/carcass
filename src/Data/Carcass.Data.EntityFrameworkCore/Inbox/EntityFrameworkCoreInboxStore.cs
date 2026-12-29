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
using Microsoft.EntityFrameworkCore;

namespace Carcass.Data.EntityFrameworkCore.Inbox;

/// <summary>
///     Entity Framework Core inbox store for idempotent message handling.
/// </summary>
/// <typeparam name="TDbContext">The DbContext type.</typeparam>
public sealed class EntityFrameworkCoreInboxStore<TDbContext> : IInboxStore where TDbContext : DbContext
{
    private static readonly TimeSpan DefaultClaimDuration = TimeSpan.FromMinutes(5);
    private readonly TDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _claimDuration;

    /// <summary>
    ///     Creates an Entity Framework Core inbox store.
    /// </summary>
    /// <param name="dbContext">The DbContext.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    /// <param name="claimDuration">The optional processing claim duration.</param>
    public EntityFrameworkCoreInboxStore(
        TDbContext dbContext,
        TimeProvider? timeProvider = null,
        TimeSpan? claimDuration = null
    )
    {
        ArgumentVerifier.NotNull(dbContext);
        TimeSpan resolvedClaimDuration = claimDuration ?? DefaultClaimDuration;
        if (resolvedClaimDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(claimDuration), "Claim duration must be positive.");

        _dbContext = dbContext;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _claimDuration = resolvedClaimDuration;
    }

    /// <summary>
    ///     Attempts to begin processing a message.
    /// </summary>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="tenantId">The optional tenant identifier.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns><c>true</c> when the message was not processed before; otherwise, false.</returns>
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
        DbSet<InboxRecord> records = _dbContext.Set<InboxRecord>();
        InboxRecord? existing = await records
            .AsNoTracking()
            .SingleOrDefaultAsync(record => record.MessageId == messageId, cancellationToken);
        if (existing is not null)
        {
            if (existing.ProcessedAt is not null || (existing.LockedUntil is not null && existing.LockedUntil > utcNow))
            {
                CarcassDataTelemetry.InboxDuplicates.Add(1);
                return false;
            }

            int updated = await records
                .Where(record => record.MessageId == messageId &&
                                 record.ProcessedAt == null &&
                                 (record.LockedUntil == null || record.LockedUntil <= utcNow))
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(record => record.TenantId, tenantId)
                        .SetProperty(record => record.LockedUntil, lockedUntil),
                    cancellationToken
                );
            if (updated == 0)
            {
                CarcassDataTelemetry.InboxDuplicates.Add(1);
                return false;
            }

            return true;
        }

        records.Add(
            new InboxRecord
            {
                MessageId = messageId,
                TenantId = tenantId,
                LockedUntil = lockedUntil
            }
        );
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            InboxRecord? local = records.Local.FirstOrDefault(record => record.MessageId == messageId);
            if (local is not null)
                _dbContext.Entry(local).State = EntityState.Detached;

            bool duplicate = false;
            try
            {
                duplicate = await records.AsNoTracking().AnyAsync(
                    record => record.MessageId == messageId,
                    cancellationToken
                );
            }
            catch
            {
                // Preserve the original write failure when the duplicate check cannot run.
            }

            if (!duplicate)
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
        InboxRecord? record = await _dbContext.Set<InboxRecord>().FindAsync([messageId], cancellationToken);
        if (record is null)
            return;

        record.ProcessedAt = _timeProvider.GetUtcNow().UtcDateTime;
        record.LockedUntil = null;
        await _dbContext.SaveChangesAsync(cancellationToken);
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
        DbSet<InboxRecord> records = _dbContext.Set<InboxRecord>();
        InboxRecord? record = await records.FindAsync([messageId], cancellationToken);
        if (record is null)
            return;

        records.Remove(record);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}