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
using Carcass.Data.MongoDb.Entities.Abstracts;
using Carcass.Data.MongoDb.Serialization;
using Carcass.Data.MongoDb.Sessions.Abstracts;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Carcass.Data.MongoDb.Sessions;

/// <summary>
///     Represents a session for interacting with a MongoDB database, providing
///     functionality for transactions and CRUD operations.
/// </summary>
public sealed partial class MongoDbSession : IMongoDbSession
{
    private readonly MongoClient _mongoClient;
    private readonly IMongoDatabase _mongoDatabase;
    private IClientSessionHandle? _clientSessionHandle;

    /// <summary>
    ///     Represents a session to interact with a MongoDB database.
    ///     Provides methods for transaction management and CRUD operations.
    /// </summary>
    public MongoDbSession(MongoClient mongoClient, IMongoDatabase mongoDatabase)
    {
        ArgumentVerifier.NotNull(mongoClient, nameof(mongoClient));
        ArgumentVerifier.NotNull(mongoDatabase, nameof(mongoDatabase));

        MongoDbBsonSerializerRegistration.EnsureRegistered();

        _mongoClient = mongoClient;
        _mongoDatabase = mongoDatabase;
    }

    /// <summary>
    ///     Represents the unique identifier for a transaction within the session.
    /// </summary>
    public BsonDocument? TransactionId { get; private set; }

    /// <summary>
    ///     Begins a new transaction asynchronously in the MongoDB session with optional session and transaction settings.
    /// </summary>
    /// <param name="clientSessionOptions">Optional settings for configuring the client session.</param>
    /// <param name="transactionOptions">Optional settings for configuring the transaction.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task BeginTransactionAsync(
        ClientSessionOptions? clientSessionOptions = null,
        TransactionOptions? transactionOptions = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_clientSessionHandle is not null)
            throw new InvalidOperationException("A transaction is already started.");

        _clientSessionHandle =
            await _mongoClient.StartSessionAsync(clientSessionOptions, cancellationToken);
        TransactionId = _clientSessionHandle.ServerSession.Id;
        _clientSessionHandle.StartTransaction(transactionOptions);
    }

    /// <summary>
    ///     Commits an ongoing MongoDB transaction and clears the active transaction state.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IClientSessionHandle session = _clientSessionHandle
                                        ?? throw new InvalidOperationException(
                                            "The transaction could not be committed due to it is not started."
                                        );

        try
        {
            await session.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            try
            {
                if (session.IsInTransaction)
                    await session.AbortTransactionAsync(CancellationToken.None);
            }
            catch
            {
                // Preserve the original commit failure.
            }

            throw;
        }
        finally
        {
            ClearTransactionState(session);
        }
    }

    /// <summary>
    ///     Rolls back the current transaction, undoing any changes made during the transaction.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous rollback operation.</returns>
    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IClientSessionHandle session = _clientSessionHandle
                                        ?? throw new InvalidOperationException(
                                            "The transaction could not be rollback due to it is not started."
                                        );

        try
        {
            await session.AbortTransactionAsync(cancellationToken);
        }
        finally
        {
            ClearTransactionState(session);
        }
    }

    private static bool IsSoftDeletable<TDocument>() where TDocument : class, IIdentifiableDocument =>
        typeof(ISoftDeletableDocument).IsAssignableFrom(typeof(TDocument));

    private void ClearTransactionState(IClientSessionHandle session)
    {
        TransactionId = null;
        _clientSessionHandle = null;
        session.Dispose();
    }

    /// <summary>
    ///     Releases resources used by the session.
    /// </summary>
    public void Dispose()
    {
        _clientSessionHandle?.Dispose();
        _clientSessionHandle = null;
        TransactionId = null;
    }

    /// <summary>
    ///     Asynchronously releases resources used by the session.
    /// </summary>
    /// <returns>A completed value task.</returns>
    public ValueTask DisposeAsync()
    {
        Dispose();

        return ValueTask.CompletedTask;
    }
}
