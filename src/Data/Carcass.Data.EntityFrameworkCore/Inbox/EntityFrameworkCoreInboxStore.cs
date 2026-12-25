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
    private readonly TDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    ///     Creates an Entity Framework Core inbox store.
    /// </summary>
    /// <param name="dbContext">The DbContext.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    public EntityFrameworkCoreInboxStore(TDbContext dbContext, TimeProvider? timeProvider = null)
    {
        ArgumentVerifier.NotNull(dbContext);

        _dbContext = dbContext;
        _timeProvider = timeProvider ?? TimeProvider.System;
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

        DbSet<InboxRecord> records = _dbContext.Set<InboxRecord>();
        if (await records.AsNoTracking().AnyAsync(record => record.MessageId == messageId, cancellationToken))
        {
            CarcassDataTelemetry.InboxDuplicates.Add(1);
            return false;
        }

        records.Add(new InboxRecord { MessageId = messageId, TenantId = tenantId });
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(records.Local.Single(record => record.MessageId == messageId)).State = EntityState.Detached;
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