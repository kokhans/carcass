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
using Carcass.Data.Core.UnitsOfWork.Abstracts;
using Carcass.Data.MongoDb.Sessions.Abstracts;
using MongoDB.Bson;

namespace Carcass.Data.MongoDb.UnitsOfWork;

/// <summary>
///     MongoDB unit of work backed by a MongoDB session.
/// </summary>
public sealed class MongoDbUnitOfWork : IUnitOfWork
{
    private readonly IMongoDbSession _mongoDbSession;
    private Guid? _transactionId;

    /// <summary>
    ///     Creates a MongoDB unit of work.
    /// </summary>
    /// <param name="mongoDbSession">The MongoDB session.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="mongoDbSession" /> is null.</exception>
    public MongoDbUnitOfWork(IMongoDbSession mongoDbSession)
    {
        ArgumentVerifier.NotNull(mongoDbSession, nameof(mongoDbSession));

        _mongoDbSession = mongoDbSession;
    }

    /// <summary>
    ///     Gets the active transaction identifier.
    /// </summary>
    public Guid? TransactionId => _transactionId;

    /// <summary>
    ///     Gets a value indicating whether a transaction is active.
    /// </summary>
    public bool HasActiveTransaction => _mongoDbSession.TransactionId is not null;

    /// <summary>
    ///     Begins a MongoDB transaction.
    /// </summary>
    /// <param name="isolationLevel">The requested isolation level, ignored by MongoDB transactions.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default
    )
    {
        await _mongoDbSession.BeginTransactionAsync(cancellationToken: cancellationToken);
        _transactionId = Guid.NewGuid();
    }

    /// <summary>
    ///     Commits the active transaction.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        await _mongoDbSession.CommitTransactionAsync(cancellationToken);
        _transactionId = null;
    }

    /// <summary>
    ///     Rolls back the active transaction.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        await _mongoDbSession.RollbackTransactionAsync(cancellationToken);
        _transactionId = null;
    }

    /// <summary>
    ///     MongoDB writes are immediate, so there are no pending changes to save.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>Zero.</returns>
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(0);
    }

    /// <summary>
    ///     Does not dispose the underlying session because it is managed by the container.
    /// </summary>
    public void Dispose()
    {
    }

    /// <summary>
    ///     Does not dispose the underlying session because it is managed by the container.
    /// </summary>
    /// <returns>A completed value task.</returns>
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}