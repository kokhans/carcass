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
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Data.Core.Entities.Abstracts;
using Carcass.Data.MongoDb.Entities.Abstracts;
using Carcass.Data.MongoDb.Options;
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
    private readonly string? _collectionPrefix;
    private readonly ITenantIdAccessor? _tenantIdAccessor;
    private readonly IUserIdAccessor? _userIdAccessor;
    private readonly TimeProvider _timeProvider;
    private IClientSessionHandle? _clientSessionHandle;

    /// <summary>
    ///     Represents a session to interact with a MongoDB database.
    ///     Provides methods for transaction management and CRUD operations.
    /// </summary>
    public MongoDbSession(MongoClient mongoClient, IMongoDatabase mongoDatabase)
        : this(mongoClient, mongoDatabase, null)
    {
    }

    /// <summary>
    ///     Represents a session to interact with a MongoDB database with session options.
    ///     Provides methods for transaction management and CRUD operations.
    /// </summary>
    public MongoDbSession(MongoClient mongoClient, IMongoDatabase mongoDatabase, MongoDbSessionOptions? options)
    {
        ArgumentVerifier.NotNull(mongoClient, nameof(mongoClient));
        ArgumentVerifier.NotNull(mongoDatabase, nameof(mongoDatabase));

        MongoDbBsonSerializerRegistration.EnsureRegistered();

        _mongoClient = mongoClient;
        _mongoDatabase = mongoDatabase;
        _collectionPrefix = options?.CollectionPrefix;
        _tenantIdAccessor = options?.TenantIdAccessor;
        _userIdAccessor = options?.UserIdAccessor;
        _timeProvider = options?.TimeProvider ?? TimeProvider.System;
    }

    /// <summary>
    ///     Gets the underlying MongoDB database.
    /// </summary>
    public IMongoDatabase Database => _mongoDatabase;

    /// <summary>
    ///     Gets the configured collection prefix.
    /// </summary>
    public string? CollectionPrefix => _collectionPrefix;

    /// <summary>
    ///     Represents the unique identifier for a transaction within the session.
    /// </summary>
    public BsonDocument? TransactionId { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a transaction is currently active.
    /// </summary>
    public bool HasActiveTransaction => _clientSessionHandle is not null;

    /// <summary>
    ///     Begins a new transaction asynchronously using provider defaults.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        BeginTransactionAsync(null, null, cancellationToken);

    /// <summary>
    ///     Begins a new transaction asynchronously in the MongoDB session with optional session and transaction settings.
    /// </summary>
    /// <param name="clientSessionOptions">Optional settings for configuring the client session.</param>
    /// <param name="transactionOptions">Optional settings for configuring the transaction.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task BeginTransactionAsync(
        ClientSessionOptions? clientSessionOptions,
        TransactionOptions? transactionOptions,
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

    private static bool IsTenantifiable<TDocument>() where TDocument : class, IIdentifiableDocument =>
        typeof(ITenantifiableDocument).IsAssignableFrom(typeof(TDocument));

    private string GetCollectionName(string collectionName) =>
        string.IsNullOrWhiteSpace(_collectionPrefix) ? collectionName : $"{_collectionPrefix}{collectionName}";

    private string? GetCurrentTenantId() => _tenantIdAccessor?.TryGetTenantId();

    private string RequireCurrentTenantId() =>
        string.IsNullOrWhiteSpace(GetCurrentTenantId())
            ? throw new InvalidOperationException("A tenant context is required for tenant-aware documents.")
            : GetCurrentTenantId()!;

    private void ApplyTenantFilter<TDocument>(
        ref FilterDefinition<TDocument> filter,
        string collectionName
    ) where TDocument : class, IIdentifiableDocument
    {
        if (!IsTenantifiable<TDocument>())
            return;

        string tenantId = GetCurrentTenantId()
                          ?? throw new InvalidOperationException(
                              $"A tenant context is required to access tenant-aware documents in collection '{collectionName}'."
                          );
        filter &= Builders<TDocument>.Filter.Eq(nameof(ITenantifiableDocument.TenantId), tenantId);
    }

    private void PrepareCreate<TDocument>(TDocument document) where TDocument : class, IIdentifiableDocument
    {
        if (IsTenantifiable<TDocument>())
        {
            string tenantId = GetCurrentTenantId()
                              ?? throw new InvalidOperationException(
                                  $"A tenant context is required to create tenant-aware document '{typeof(TDocument).Name}'."
                              );
            ITenantifiableDocument tenantDocument = (ITenantifiableDocument) document;
            if (string.IsNullOrWhiteSpace(tenantDocument.TenantId))
                tenantDocument.TenantId = tenantId;
            else if (!string.Equals(tenantDocument.TenantId, tenantId, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"Cannot create document for tenant '{tenantDocument.TenantId}' while tenant '{tenantId}' is active."
                );
        }

        if (document is IMongoDbAuditableDocument auditable)
        {
            auditable.CreatedAt = _timeProvider.GetUtcNow().UtcDateTime;
            auditable.CreatedBy = _userIdAccessor?.TryGetUserId();
        }
    }

    private void PrepareUpdate<TDocument>(TDocument document) where TDocument : class, IIdentifiableDocument
    {
        if (IsTenantifiable<TDocument>())
        {
            string tenantId = RequireCurrentTenantId();
            ITenantifiableDocument tenantDocument = (ITenantifiableDocument) document;
            if (string.IsNullOrWhiteSpace(tenantDocument.TenantId))
                tenantDocument.TenantId = tenantId;
            else if (!string.Equals(tenantDocument.TenantId, tenantId, StringComparison.Ordinal))
                throw new InvalidOperationException("Tenant identifier cannot be changed.");
        }

        if (document is IMongoDbAuditableDocument auditable)
        {
            auditable.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;
            auditable.UpdatedBy = _userIdAccessor?.TryGetUserId();
        }
    }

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