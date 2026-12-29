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

using System.Linq.Expressions;
using Carcass.Core;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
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
public sealed class MongoDbSession : IMongoDbSession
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
        ArgumentVerifier.NotNull(mongoClient);
        ArgumentVerifier.NotNull(mongoDatabase);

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

    private async Task<IAsyncCursor<TDocument>> FindAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        FilterDefinition<TDocument> filter,
        CancellationToken cancellationToken,
        FindOptions<TDocument, TDocument>? options = null
    ) where TDocument : class, IIdentifiableDocument
    {
        if (_clientSessionHandle is not null)
            return await collection.FindAsync(_clientSessionHandle, filter, options, cancellationToken);

        return await collection.FindAsync(filter, options, cancellationToken);
    }

    private async Task<long> CountDocumentsAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        FilterDefinition<TDocument> filter,
        CancellationToken cancellationToken
    ) where TDocument : class, IIdentifiableDocument
    {
        if (_clientSessionHandle is not null)
            return await collection.CountDocumentsAsync(
                _clientSessionHandle,
                filter,
                cancellationToken: cancellationToken
            );

        return await collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
    }

    /// <summary>
    ///     Retrieves a document of a specified type from a MongoDB collection by its string identifier.
    /// </summary>
    public async Task<TDocument?> GetByIdAsync<TDocument>(
        string collectionName,
        string id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotNull(id);

        if (!ObjectId.TryParse(id, out ObjectId objectId))
            throw new ArgumentException($"Invalid MongoDB ObjectId: '{id}'.", nameof(id));

        return await GetByIdAsync<TDocument>(collectionName, objectId, cancellationToken);
    }

    /// <summary>
    ///     Retrieves a document of the specified type from the default collection by its string identifier.
    /// </summary>
    public async Task<TDocument?> GetByIdAsync<TDocument>(string id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(id);

        return await GetByIdAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);
    }

    /// <summary>
    ///     Retrieves a document of the specified type by its <see cref="ObjectId" /> from the given collection.
    /// </summary>
    public async Task<TDocument?> GetByIdAsync<TDocument>(
        string collectionName,
        ObjectId id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotDefault(id);

        FilterDefinition<TDocument> filterDefinition = Builders<TDocument>.Filter.Eq(d => d.Id, id);

        if (IsSoftDeletable<TDocument>())
            filterDefinition &= Builders<TDocument>.Filter.Eq(nameof(ISoftDeletableDocument.IsDeleted), false);
        ApplyTenantFilter(ref filterDefinition, collectionName);

        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));
        using IAsyncCursor<TDocument> cursor = await FindAsync(collection, filterDefinition, cancellationToken);

        return await cursor.SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    ///     Retrieves a document of the specified type by its <see cref="ObjectId" /> from the default collection.
    /// </summary>
    public async Task<TDocument?> GetByIdAsync<TDocument>(ObjectId id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotDefault(id);

        return await GetByIdAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);
    }

    /// <summary>
    ///     Executes a query against the specified MongoDB collection.
    /// </summary>
    public async Task<IList<TDocument>> QueryAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);

        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));

        FilterDefinition<TDocument> filterDefinition = Builders<TDocument>.Filter.Empty;

        if (IsSoftDeletable<TDocument>())
            filterDefinition &= Builders<TDocument>.Filter.Eq(nameof(ISoftDeletableDocument.IsDeleted), false);
        ApplyTenantFilter(ref filterDefinition, collectionName);

        if (filter is not null)
            filterDefinition &= filter;

        using IAsyncCursor<TDocument> cursor = await FindAsync(collection, filterDefinition, cancellationToken);

        return await cursor.ToListAsync(cancellationToken);
    }

    /// <summary>
    ///     Executes a query against the default collection for the document type.
    /// </summary>
    public async Task<IList<TDocument>> QueryAsync<TDocument>(
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        return await QueryAsync(typeof(TDocument).Name, filter, cancellationToken);
    }

    /// <summary>
    ///     Executes a query with database-side ordering and limiting against the specified MongoDB collection.
    /// </summary>
    public async Task<IList<TDocument>> QueryOrderedAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter,
        Expression<Func<TDocument, object>> orderBy,
        bool descending = false,
        int? limit = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotNull(orderBy);
        if (limit is <= 0)
            throw new ArgumentOutOfRangeException(nameof(limit), "The query limit must be positive.");

        FilterDefinition<TDocument> filterDefinition = Builders<TDocument>.Filter.Empty;
        if (IsSoftDeletable<TDocument>())
            filterDefinition &= Builders<TDocument>.Filter.Eq(nameof(ISoftDeletableDocument.IsDeleted), false);
        ApplyTenantFilter(ref filterDefinition, collectionName);
        if (filter is not null)
            filterDefinition &= filter;

        SortDefinition<TDocument> sortDefinition = descending
            ? Builders<TDocument>.Sort.Descending(orderBy)
            : Builders<TDocument>.Sort.Ascending(orderBy);
        FindOptions<TDocument, TDocument> options = new() {Sort = sortDefinition};
        if (limit.HasValue)
            options.Limit = limit.Value;

        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));
        using IAsyncCursor<TDocument> cursor = await FindAsync(
            collection,
            filterDefinition,
            cancellationToken,
            options
        );
        return await cursor.ToListAsync(cancellationToken);
    }

    /// <summary>
    ///     Counts the number of documents in a MongoDB collection based on the specified filter.
    /// </summary>
    public async Task<long> CountAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);

        FilterDefinition<TDocument> filterDefinition = Builders<TDocument>.Filter.Empty;

        if (IsSoftDeletable<TDocument>())
            filterDefinition &= Builders<TDocument>.Filter.Eq(nameof(ISoftDeletableDocument.IsDeleted), false);
        ApplyTenantFilter(ref filterDefinition, collectionName);

        if (filter is not null)
            filterDefinition &= filter;

        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));

        return await CountDocumentsAsync(collection, filterDefinition, cancellationToken);
    }

    /// <summary>
    ///     Counts the number of documents in the default collection matching the specified filter.
    /// </summary>
    public async Task<long> CountAsync<TDocument>(
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        return await CountAsync(typeof(TDocument).Name, filter, cancellationToken);
    }

    private async Task InsertOneAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        TDocument document,
        CancellationToken cancellationToken
    ) where TDocument : class, IIdentifiableDocument
    {
        if (_clientSessionHandle is not null)
            await collection.InsertOneAsync(_clientSessionHandle, document, null, cancellationToken);
        else
            await collection.InsertOneAsync(document, null, cancellationToken);
    }

    private async Task<ReplaceOneResult> ReplaceOneAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        FilterDefinition<TDocument> filter,
        TDocument document,
        CancellationToken cancellationToken
    ) where TDocument : class, IIdentifiableDocument
    {
        if (_clientSessionHandle is not null)
            return await collection.ReplaceOneAsync(
                _clientSessionHandle,
                filter,
                document,
                cancellationToken: cancellationToken
            );

        return await collection.ReplaceOneAsync(filter, document, cancellationToken: cancellationToken);
    }

    private async Task<DeleteResult> DeleteOneAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        FilterDefinition<TDocument> filter,
        CancellationToken cancellationToken
    ) where TDocument : class, IIdentifiableDocument
    {
        if (_clientSessionHandle is not null)
            return await collection.DeleteOneAsync(_clientSessionHandle, filter, cancellationToken: cancellationToken);

        return await collection.DeleteOneAsync(filter, cancellationToken: cancellationToken);
    }

    /// <summary>
    ///     Ensures an index exists for a collection.
    /// </summary>
    public async Task EnsureIndexAsync<TDocument>(
        string collectionName,
        IndexKeysDefinition<TDocument> keys,
        CreateIndexOptions? options = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotNull(keys);

        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));
        await collection.Indexes.CreateOneAsync(
            new CreateIndexModel<TDocument>(keys, options),
            null,
            cancellationToken
        );
    }

    /// <summary>
    ///     Asynchronously creates a document in the specified collection within the MongoDB database.
    /// </summary>
    public async Task CreateAsync<TDocument>(
        string collectionName,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotNull(document);

        PrepareCreate(document);
        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));
        await InsertOneAsync(collection, document, cancellationToken);
    }

    /// <summary>
    ///     Asynchronously creates a document of the specified type in the default collection.
    /// </summary>
    public async Task CreateAsync<TDocument>(TDocument document, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(document);

        await CreateAsync(typeof(TDocument).Name, document, cancellationToken);
    }

    /// <summary>
    ///     Updates an existing document in the specified collection.
    /// </summary>
    public async Task UpdateAsync<TDocument>(
        string collectionName,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotNull(document);

        PrepareUpdate(document);
        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));
        FilterDefinition<TDocument> filterDefinition = Builders<TDocument>.Filter.Eq(d => d.Id, document.Id);
        ApplyTenantFilter(ref filterDefinition, collectionName);
        ReplaceOneResult result = await ReplaceOneAsync(collection, filterDefinition, document, cancellationToken);
        if (result.MatchedCount == 0)
            throw new InvalidOperationException(
                $"Document with id '{document.Id}' was not found in collection '{collectionName}'."
            );
    }

    /// <summary>
    ///     Updates an existing document of the specified type in the default collection.
    /// </summary>
    public async Task UpdateAsync<TDocument>(TDocument document, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(document);

        await UpdateAsync(typeof(TDocument).Name, document, cancellationToken);
    }

    /// <summary>
    ///     Replaces a document only when it matches the specified filter.
    /// </summary>
    public async Task<bool> TryReplaceAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>> filter,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotNull(filter);
        ArgumentVerifier.NotNull(document);

        PrepareUpdate(document);
        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));
        FilterDefinition<TDocument> filterDefinition = Builders<TDocument>.Filter.Empty;
        if (IsSoftDeletable<TDocument>())
            filterDefinition &= Builders<TDocument>.Filter.Eq(nameof(ISoftDeletableDocument.IsDeleted), false);
        ApplyTenantFilter(ref filterDefinition, collectionName);
        filterDefinition &= filter;
        ReplaceOneResult result = await ReplaceOneAsync(collection, filterDefinition, document, cancellationToken);
        return result.MatchedCount > 0;
    }

    /// <summary>
    ///     Deletes a document of the specified type from the MongoDB collection using its string identifier.
    /// </summary>
    public async Task DeleteAsync<TDocument>(
        string collectionName,
        string id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotNull(id);

        if (!ObjectId.TryParse(id, out ObjectId objectId))
            throw new ArgumentException($"Invalid MongoDB ObjectId: '{id}'.", nameof(id));

        await DeleteAsync<TDocument>(collectionName, objectId, cancellationToken);
    }

    /// <summary>
    ///     Deletes a document of the specified type from the default collection using its unique identifier.
    /// </summary>
    public async Task DeleteAsync<TDocument>(string id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(id);

        await DeleteAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);
    }

    /// <summary>
    ///     Deletes a document from the specified MongoDB collection.
    /// </summary>
    public async Task DeleteAsync<TDocument>(
        string collectionName,
        ObjectId id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName);
        ArgumentVerifier.NotDefault(id);

        if (IsSoftDeletable<TDocument>())
        {
            TDocument? document = await GetByIdAsync<TDocument>(collectionName, id, cancellationToken);
            if (document is null)
                return;

            ((ISoftDeletableDocument) document).IsDeleted = true;
            await UpdateAsync(collectionName, document, cancellationToken);

            return;
        }

        IMongoCollection<TDocument> collection =
            _mongoDatabase.GetCollection<TDocument>(GetCollectionName(collectionName));
        FilterDefinition<TDocument> deleteFilter = Builders<TDocument>.Filter.Eq(d => d.Id, id);
        ApplyTenantFilter(ref deleteFilter, collectionName);
        DeleteResult result = await DeleteOneAsync(collection, deleteFilter, cancellationToken);
        if (result.DeletedCount == 0)
            throw new InvalidOperationException(
                $"Document with id '{id}' was not found in collection '{collectionName}'."
            );
    }

    /// <summary>
    ///     Asynchronously deletes a document of the specified type from the default collection by its <see cref="ObjectId" />.
    /// </summary>
    public async Task DeleteAsync<TDocument>(ObjectId id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotDefault(id);

        await DeleteAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);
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