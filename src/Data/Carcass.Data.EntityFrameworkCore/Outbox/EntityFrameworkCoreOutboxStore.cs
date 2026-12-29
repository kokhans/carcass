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
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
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
    private readonly ITenantIdAccessor? _tenantIdAccessor;
    private readonly IUserIdAccessor? _userIdAccessor;
    private readonly ICorrelationIdAccessor? _correlationIdAccessor;

    /// <summary>
    ///     Creates an Entity Framework Core outbox store.
    /// </summary>
    /// <param name="dbContext">The DbContext.</param>
    /// <param name="tenantIdAccessor">The optional tenant identifier accessor.</param>
    /// <param name="userIdAccessor">The optional user identifier accessor.</param>
    /// <param name="correlationIdAccessor">The optional correlation identifier accessor.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dbContext" /> is null.</exception>
    public EntityFrameworkCoreOutboxStore(
        TDbContext dbContext,
        ITenantIdAccessor? tenantIdAccessor = null,
        IUserIdAccessor? userIdAccessor = null,
        ICorrelationIdAccessor? correlationIdAccessor = null
    )
    {
        ArgumentVerifier.NotNull(dbContext);

        _dbContext = dbContext;
        _tenantIdAccessor = tenantIdAccessor;
        _userIdAccessor = userIdAccessor;
        _correlationIdAccessor = correlationIdAccessor;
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
        ArgumentVerifier.NotNull(message);

        DbSet<OutboxRecord> records = _dbContext.Set<OutboxRecord>();
        if (await HasDuplicateAsync(message, cancellationToken))
            return;

        message.TenantId ??= _tenantIdAccessor?.TryGetTenantId();
        message.UserId ??= _userIdAccessor?.TryGetUserId();
        message.CorrelationId ??= _correlationIdAccessor?.TryGetCorrelationId();
        records.Add(ToRecord(message));
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            OutboxRecord? local = records.Local.FirstOrDefault(record => record.Id == message.Id);
            if (local is not null)
                _dbContext.Entry(local).State = EntityState.Detached;

            bool duplicate = false;
            try
            {
                duplicate = await HasDuplicateAsync(message, cancellationToken);
            }
            catch
            {
                // Preserve the original write failure when the duplicate check cannot run.
            }

            if (!duplicate)
                throw;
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

        List<OutboxRecord> records = await _dbContext.Set<OutboxRecord>()
            .AsNoTracking()
            .Where(record => record.ProcessedAt == null &&
                             record.DeadLetteredAt == null &&
                             (record.NextAttemptAt == null || record.NextAttemptAt <= utcNow))
            .OrderBy(record => record.OccurredAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        return records.Select(ToMessage).ToArray();
    }

    /// <summary>
    ///     Atomically claims pending messages for processing and leases them to the caller.
    /// </summary>
    /// <param name="batchSize">The maximum batch size.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="lockOwner">The unique processor identifier that receives the leases.</param>
    /// <param name="lockDuration">How long each claimed message remains leased.</param>
    /// <param name="maxAttempts">The maximum delivery attempts allowed before dead-lettering.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The claimed messages.</returns>
    public async Task<IReadOnlyList<OutboxMessage>> ClaimPendingAsync(
        int batchSize,
        DateTime utcNow,
        string lockOwner,
        TimeSpan lockDuration,
        int maxAttempts,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);
        if (string.IsNullOrWhiteSpace(lockOwner))
            throw new ArgumentException("Outbox lock owner cannot be empty.", nameof(lockOwner));
        if (lockDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(lockDuration), "Lock duration must be positive.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxAttempts);

        DbSet<OutboxRecord> records = _dbContext.Set<OutboxRecord>();
        List<OutboxRecord> candidates = await records
            .AsNoTracking()
            .Where(record => record.ProcessedAt == null &&
                             record.DeadLetteredAt == null &&
                             record.Attempts < maxAttempts &&
                             (record.NextAttemptAt == null || record.NextAttemptAt <= utcNow) &&
                             (record.LockedUntil == null || record.LockedUntil <= utcNow))
            .OrderBy(record => record.OccurredAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (candidates.Count == 0)
            return [];

        Guid[] candidateIds = candidates.Select(record => record.Id).ToArray();
        DateTime lockedUntil = utcNow.Add(lockDuration);
        int updated = await records
            .Where(record => candidateIds.Contains(record.Id) &&
                             record.ProcessedAt == null &&
                             record.DeadLetteredAt == null &&
                             record.Attempts < maxAttempts &&
                             (record.NextAttemptAt == null || record.NextAttemptAt <= utcNow) &&
                             (record.LockedUntil == null || record.LockedUntil <= utcNow))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(record => record.LockedUntil, lockedUntil)
                    .SetProperty(record => record.LockOwner, lockOwner),
                cancellationToken
            );
        if (updated == 0)
            return [];

        List<OutboxRecord> claimed = await records
            .AsNoTracking()
            .Where(record => candidateIds.Contains(record.Id) &&
                             record.LockOwner == lockOwner &&
                             record.LockedUntil == lockedUntil)
            .OrderBy(record => record.OccurredAt)
            .ToListAsync(cancellationToken);
        return claimed.Select(ToMessage).ToArray();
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
        await _dbContext.Set<OutboxRecord>()
            .Where(record => record.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(record => record.ProcessedAt, processedAt)
                    .SetProperty(record => record.LastError, (string?) null)
                    .SetProperty(record => record.LockedUntil, (DateTime?) null)
                    .SetProperty(record => record.LockOwner, (string?) null),
                cancellationToken
            );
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
        await _dbContext.Set<OutboxRecord>()
            .Where(record => record.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(record => record.Attempts, record => record.Attempts + 1)
                    .SetProperty(record => record.LastError, error)
                    .SetProperty(record => record.NextAttemptAt, nextAttemptAt)
                    .SetProperty(record => record.LockedUntil, (DateTime?) null)
                    .SetProperty(record => record.LockOwner, (string?) null),
                cancellationToken
            );
    }

    /// <summary>
    ///     Marks a message as dead-lettered after exhausting its delivery attempts.
    /// </summary>
    /// <param name="id">The message identifier.</param>
    /// <param name="error">The error message.</param>
    /// <param name="deadLetteredAt">The UTC dead-letter timestamp.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task MarkDeadLetteredAsync(
        Guid id,
        string error,
        DateTime deadLetteredAt,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _dbContext.Set<OutboxRecord>()
            .Where(record => record.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(record => record.Attempts, record => record.Attempts + 1)
                    .SetProperty(record => record.LastError, error)
                    .SetProperty(record => record.NextAttemptAt, (DateTime?) null)
                    .SetProperty(record => record.DeadLetteredAt, deadLetteredAt)
                    .SetProperty(record => record.LockedUntil, (DateTime?) null)
                    .SetProperty(record => record.LockOwner, (string?) null),
                cancellationToken
            );
    }

    private Task<bool> HasDuplicateAsync(OutboxMessage message, CancellationToken cancellationToken) =>
        _dbContext.Set<OutboxRecord>().AsNoTracking().AnyAsync(
            record => record.Id == message.Id ||
                      (message.IdempotencyKey != null && record.IdempotencyKey == message.IdempotencyKey),
            cancellationToken
        );

    private static OutboxMessage ToMessage(OutboxRecord record) => new()
    {
        Id = record.Id,
        Type = record.Type,
        Payload = record.Payload,
        TenantId = record.TenantId,
        UserId = record.UserId,
        CorrelationId = record.CorrelationId,
        IdempotencyKey = record.IdempotencyKey,
        OccurredAt = record.OccurredAt,
        ProcessedAt = record.ProcessedAt,
        Attempts = record.Attempts,
        LastError = record.LastError,
        NextAttemptAt = record.NextAttemptAt,
        LockedUntil = record.LockedUntil,
        LockOwner = record.LockOwner,
        DeadLetteredAt = record.DeadLetteredAt
    };

    private static OutboxRecord ToRecord(OutboxMessage message) => new()
    {
        Id = message.Id,
        Type = message.Type,
        Payload = message.Payload,
        TenantId = message.TenantId,
        UserId = message.UserId,
        CorrelationId = message.CorrelationId,
        IdempotencyKey = message.IdempotencyKey,
        OccurredAt = message.OccurredAt,
        ProcessedAt = message.ProcessedAt,
        Attempts = message.Attempts,
        LastError = message.LastError,
        NextAttemptAt = message.NextAttemptAt,
        LockedUntil = message.LockedUntil,
        LockOwner = message.LockOwner,
        DeadLetteredAt = message.DeadLetteredAt
    };
}