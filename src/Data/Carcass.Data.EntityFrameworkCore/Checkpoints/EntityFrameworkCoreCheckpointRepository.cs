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
using Carcass.Data.Core.EventSourcing.Checkpoints.Abstracts;
using Carcass.Data.Core.EventSourcing.Checkpoints.Repositories.Abstracts;
using Microsoft.EntityFrameworkCore;

namespace Carcass.Data.EntityFrameworkCore.Checkpoints;

/// <summary>
///     Entity Framework Core event stream checkpoint repository.
/// </summary>
/// <typeparam name="TDbContext">The DbContext type.</typeparam>
public sealed class EntityFrameworkCoreCheckpointRepository<TDbContext> : ICheckpointRepository where TDbContext : DbContext
{
    private readonly TDbContext _dbContext;
    private readonly ITenantIdAccessor? _tenantIdAccessor;

    /// <summary>
    ///     Creates an Entity Framework Core checkpoint repository.
    /// </summary>
    /// <param name="dbContext">The DbContext.</param>
    /// <param name="tenantIdAccessor">The optional tenant identifier accessor.</param>
    public EntityFrameworkCoreCheckpointRepository(TDbContext dbContext, ITenantIdAccessor? tenantIdAccessor = null)
    {
        ArgumentVerifier.NotNull(dbContext, nameof(dbContext));

        _dbContext = dbContext;
        _tenantIdAccessor = tenantIdAccessor;
    }

    /// <summary>
    ///     Loads a checkpoint for a stream and group.
    /// </summary>
    /// <param name="streamName">The stream name.</param>
    /// <param name="groupName">The consumer group name.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The checkpoint, or null when not found.</returns>
    public async Task<ICheckpoint?> LoadCheckpointAsync(
        string streamName,
        string groupName,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(streamName, nameof(streamName));
        ArgumentVerifier.NotNull(groupName, nameof(groupName));

        string? tenantId = _tenantIdAccessor?.TryGetTenantId();
        return await _dbContext.Set<CheckpointRecord>()
            .AsNoTracking()
            .SingleOrDefaultAsync(record =>
                    record.GroupName == groupName &&
                    record.StreamName == streamName &&
                    record.TenantId == tenantId,
                cancellationToken
            );
    }

    /// <summary>
    ///     Saves a checkpoint position.
    /// </summary>
    /// <param name="streamName">The stream name.</param>
    /// <param name="groupName">The consumer group name.</param>
    /// <param name="position">The committed position.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task SaveCheckpointAsync(
        string streamName,
        string groupName,
        long position,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(streamName, nameof(streamName));
        ArgumentVerifier.NotNull(groupName, nameof(groupName));

        string? tenantId = _tenantIdAccessor?.TryGetTenantId();
        DbSet<CheckpointRecord> checkpoints = _dbContext.Set<CheckpointRecord>();
        CheckpointRecord? existing = await checkpoints.FindAsync([groupName, streamName], cancellationToken);
        if (existing is null)
        {
            checkpoints.Add(
                new CheckpointRecord
                {
                    GroupName = groupName,
                    StreamName = streamName,
                    CommittedPosition = position,
                    TenantId = tenantId
                }
            );
        }
        else
        {
            existing.CommittedPosition = position;
            existing.TenantId = tenantId;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}