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

using System.Data;
using Carcass.Core;
using Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;
using Carcass.Data.EntityFrameworkCore.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.Sessions.Abstracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Carcass.Data.EntityFrameworkCore.Sessions;

/// <summary>
///     Represents a session for interacting with Entity Framework Core, encapsulating database
///     context operations, transactions, and entity management functionalities.
/// </summary>
/// <typeparam name="TDbContext">
///     The type of the database context, constrained to inherit from
///     <see cref="EntityFrameworkCoreDbContext{TDbContext}" />.
/// </typeparam>
public sealed class EntityFrameworkCoreSession<TDbContext> : IEntityFrameworkCoreSession
    where TDbContext : EntityFrameworkCoreDbContext<TDbContext>
{
    private readonly TDbContext _dbContext;
    private bool _disposed;
    private IDbContextTransaction? _dbContextTransaction;

    /// <summary>
    ///     Provides an implementation of the <see cref="IEntityFrameworkCoreSession" /> interface to manage
    ///     entity persistence using a specified Entity Framework Core DbContext.
    /// </summary>
    public EntityFrameworkCoreSession(TDbContext dbContext)
    {
        ArgumentVerifier.NotNull(dbContext, nameof(dbContext));

        _dbContext = dbContext;
    }

    /// <summary>
    ///     Represents the unique identifier of the active database transaction.
    /// </summary>
    public Guid? TransactionId { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a transaction is currently active.
    /// </summary>
    public bool HasActiveTransaction => _dbContextTransaction is not null;

    /// <summary>
    ///     Begins a database transaction with the default isolation level.
    /// </summary>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

    /// <summary>
    ///     Begins a database transaction with the specified isolation level.
    /// </summary>
    /// <param name="isolationLevel">The isolation level for the transaction.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task BeginTransactionAsync(
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();

        if (_dbContextTransaction is not null)
            throw new InvalidOperationException("A transaction is already started.");

        _dbContextTransaction = await _dbContext.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
        TransactionId = _dbContextTransaction.TransactionId;
    }

    /// <summary>
    ///     Commits the current database transaction asynchronously.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token used to cancel the commit operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();

        IDbContextTransaction transaction = _dbContextTransaction
                                            ?? throw new InvalidOperationException(
                                                "The transaction could not be committed due to it is not started.");

        try
        {
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch
            {
                // Preserve the original commit failure.
            }

            throw;
        }
        finally
        {
            ClearTransactionState();
        }
    }

    /// <summary>
    ///     Rolls back the current database transaction asynchronously if it has been started.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();

        IDbContextTransaction transaction = _dbContextTransaction
                                            ?? throw new InvalidOperationException(
                                                "The transaction could not be rollback due to it is not started.");

        try
        {
            await transaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            ClearTransactionState();
        }
    }

    private void ClearTransactionState()
    {
        _dbContextTransaction?.Dispose();
        _dbContextTransaction = null;
        TransactionId = null;
    }

    private void ThrowIfDisposed() =>
        ObjectDisposedException.ThrowIf(_disposed, nameof(EntityFrameworkCoreSession<TDbContext>));

    /// <summary>
    ///     Asynchronously saves all changes made in the current session using the associated database context.
    /// </summary>
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    ///     Asynchronously creates a new entity in the database context.
    /// </summary>
    public async Task CreateAsync<TIdentifiableEntity>(
        TIdentifiableEntity entity,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(entity, nameof(entity));
        ThrowIfDisposed();

        await _dbContext.Set<TIdentifiableEntity>().AddAsync(entity, cancellationToken);
    }

    /// <summary>
    ///     Updates the specified entity within the current context.
    /// </summary>
    public Task UpdateAsync<TIdentifiableEntity>(
        TIdentifiableEntity entity,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(entity, nameof(entity));
        ThrowIfDisposed();

        _dbContext.Set<TIdentifiableEntity>().Update(entity);

        return Task.CompletedTask;
    }

    /// <summary>
    ///     Deletes an entity of the specified type identified by the given ID from the database asynchronously.
    /// </summary>
    public async Task DeleteAsync<TIdentifiableEntity>(
        Guid id,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotDefault(id, nameof(id));
        ThrowIfDisposed();

        TIdentifiableEntity entity = await GetByIdAsync<TIdentifiableEntity>(id, true, cancellationToken);

        _dbContext.Set<TIdentifiableEntity>().Remove(entity);
    }

    /// <summary>
    ///     Attempts to retrieve an entity of the specified type by its unique identifier.
    /// </summary>
    public async Task<TIdentifiableEntity?> TryGetByIdAsync<TIdentifiableEntity>(
        Guid id,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotDefault(id, nameof(id));
        ThrowIfDisposed();

        return asNoTracking == false
            ? await _dbContext
                .Set<TIdentifiableEntity>()
                .SingleOrDefaultAsync(e => e.Id == id, cancellationToken)
            : await _dbContext
                .Set<TIdentifiableEntity>()
                .AsNoTracking()
                .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    /// <summary>
    ///     Attempts to asynchronously retrieve an entity by its unique identifier and tenant identifier.
    /// </summary>
    public async Task<TTenantifiableEntity?> TryGetByIdAsync<TTenantifiableEntity>(
        Guid id,
        string? tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TTenantifiableEntity : class, ITenantifiableEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotDefault(id, nameof(id));
        ThrowIfDisposed();

        return asNoTracking == false
            ? await _dbContext
                .Set<TTenantifiableEntity>()
                .SingleOrDefaultAsync(te => te.Id == id && te.TenantId == tenantId, cancellationToken)
            : await _dbContext
                .Set<TTenantifiableEntity>()
                .AsNoTracking()
                .SingleOrDefaultAsync(te => te.Id == id && te.TenantId == tenantId, cancellationToken);
    }

    /// <summary>
    ///     Retrieves an entity of type <typeparamref name="TIdentifiableEntity" /> by its unique identifier.
    /// </summary>
    public async Task<TIdentifiableEntity> GetByIdAsync<TIdentifiableEntity>(
        Guid id,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotDefault(id, nameof(id));

        TIdentifiableEntity? entity = await TryGetByIdAsync<TIdentifiableEntity>(id, asNoTracking, cancellationToken);

        return entity ?? throw new InvalidOperationException($"Entity {id} not found.");
    }

    /// <summary>
    ///     Retrieves a tenant-aware entity by its unique identifier and tenant identifier.
    /// </summary>
    public async Task<TTenantifiableEntity> GetByIdAsync<TTenantifiableEntity>(
        Guid id,
        string? tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TTenantifiableEntity : class, ITenantifiableEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotDefault(id, nameof(id));

        TTenantifiableEntity? entity =
            await TryGetByIdAsync<TTenantifiableEntity>(id, tenantId, asNoTracking, cancellationToken);

        return entity ?? throw new InvalidOperationException($"Entity {id} not found.");
    }

    /// <summary>
    ///     Retrieves a queryable collection of entities of the specified type.
    /// </summary>
    public IQueryable<TIdentifiableEntity> Query<TIdentifiableEntity>(
        bool asNoTracking = false
    ) where TIdentifiableEntity : class, IIdentifiableEntity
    {
        ThrowIfDisposed();

        return asNoTracking == false
            ? _dbContext.Set<TIdentifiableEntity>()
            : _dbContext.Set<TIdentifiableEntity>().AsNoTracking();
    }

    /// <summary>
    ///     Retrieves a queryable collection of tenant-aware entities for a specific tenant.
    /// </summary>
    public IQueryable<TTenantifiableEntity> Query<TTenantifiableEntity>(
        string? tenantId,
        bool asNoTracking = false
    ) where TTenantifiableEntity : class, ITenantifiableEntity
    {
        ThrowIfDisposed();

        return asNoTracking == false
            ? _dbContext
                .Set<TTenantifiableEntity>()
                .Where(te => te.TenantId == tenantId)
            : _dbContext
                .Set<TTenantifiableEntity>()
                .Where(te => te.TenantId == tenantId)
                .AsNoTracking();
    }

    /// <summary>
    ///     Disposes resources used by the current session.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        ClearTransactionState();
        _dbContext.Dispose();
    }

    /// <summary>
    ///     Asynchronously disposes the session and any associated resources.
    /// </summary>
    /// <returns>A ValueTask representing the asynchronous operation.</returns>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;
        ClearTransactionState();
        await _dbContext.DisposeAsync();
    }
}