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
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Data.Core.EventSourcing.Snapshotting.Abstracts;
using Carcass.Data.Core.EventSourcing.Snapshotting.Repositories.Abstracts;
using Microsoft.EntityFrameworkCore;

namespace Carcass.Data.EntityFrameworkCore.Snapshotting;

/// <summary>
///     Entity Framework Core snapshot repository.
/// </summary>
/// <typeparam name="TDbContext">The DbContext type.</typeparam>
public sealed class EntityFrameworkCoreSnapshotRepository<TDbContext> : ISnapshotRepository where TDbContext : DbContext
{
    private readonly TDbContext _dbContext;
    private readonly ITenantIdAccessor? _tenantIdAccessor;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    ///     Creates an Entity Framework Core snapshot repository.
    /// </summary>
    /// <param name="dbContext">The DbContext.</param>
    /// <param name="tenantIdAccessor">The optional tenant identifier accessor.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    public EntityFrameworkCoreSnapshotRepository(
        TDbContext dbContext,
        ITenantIdAccessor? tenantIdAccessor = null,
        TimeProvider? timeProvider = null
    )
    {
        ArgumentVerifier.NotNull(dbContext, nameof(dbContext));

        _dbContext = dbContext;
        _tenantIdAccessor = tenantIdAccessor;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    ///     Loads a snapshot for an aggregate key.
    /// </summary>
    /// <param name="aggregateKey">The aggregate key.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The snapshot, or null when not found.</returns>
    public async Task<ISnapshot?> LoadSnapshotAsync(string aggregateKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(aggregateKey, nameof(aggregateKey));

        string? tenantId = _tenantIdAccessor?.TryGetTenantId();
        return await _dbContext.Set<SnapshotRecord>()
            .AsNoTracking()
            .SingleOrDefaultAsync(record =>
                    record.AggregateKey == aggregateKey &&
                    record.TenantId == tenantId,
                cancellationToken
            );
    }

    /// <summary>
    ///     Saves a snapshot.
    /// </summary>
    /// <param name="aggregateKey">The aggregate key.</param>
    /// <param name="aggregateSchemaVersion">The aggregate schema version.</param>
    /// <param name="payload">The serialized aggregate payload.</param>
    /// <param name="takeSnapshotAfterEventsCount">The snapshot event count.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task SaveSnapshotAsync(
        string aggregateKey,
        long aggregateSchemaVersion,
        string? payload,
        long takeSnapshotAfterEventsCount,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(aggregateKey, nameof(aggregateKey));

        string? tenantId = _tenantIdAccessor?.TryGetTenantId();
        DbSet<SnapshotRecord> snapshots = _dbContext.Set<SnapshotRecord>();
        SnapshotRecord? existing = await snapshots.FindAsync([aggregateKey], cancellationToken);
        if (existing is null)
        {
            snapshots.Add(
                new SnapshotRecord
                {
                    AggregateKey = aggregateKey,
                    AggregateSchemaVersion = aggregateSchemaVersion,
                    Payload = payload,
                    TakeSnapshotAfterEventsCount = takeSnapshotAfterEventsCount,
                    Timestamp = _timeProvider.GetUtcNow().UtcDateTime,
                    TenantId = tenantId
                }
            );
        }
        else
        {
            existing.AggregateSchemaVersion = aggregateSchemaVersion;
            existing.Payload = payload;
            existing.TakeSnapshotAfterEventsCount = takeSnapshotAfterEventsCount;
            existing.Timestamp = _timeProvider.GetUtcNow().UtcDateTime;
            existing.TenantId = tenantId;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}