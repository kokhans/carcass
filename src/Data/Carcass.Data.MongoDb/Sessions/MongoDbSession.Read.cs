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
using Carcass.Data.MongoDb.Entities.Abstracts;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Carcass.Data.MongoDb.Sessions;

public sealed partial class MongoDbSession
{
    private async Task<IAsyncCursor<TDocument>> FindAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        FilterDefinition<TDocument> filter,
        CancellationToken cancellationToken
    ) where TDocument : class, IIdentifiableDocument
    {
        if (_clientSessionHandle is not null)
            return await collection.FindAsync(_clientSessionHandle, filter, cancellationToken: cancellationToken);

        return await collection.FindAsync(filter, cancellationToken: cancellationToken);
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

        ArgumentVerifier.NotNull(collectionName, nameof(collectionName));
        ArgumentVerifier.NotNull(id, nameof(id));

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

        ArgumentVerifier.NotNull(id, nameof(id));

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

        ArgumentVerifier.NotNull(collectionName, nameof(collectionName));
        ArgumentVerifier.NotDefault(id, nameof(id));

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

        ArgumentVerifier.NotDefault(id, nameof(id));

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

        ArgumentVerifier.NotNull(collectionName, nameof(collectionName));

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
    ///     Counts the number of documents in a MongoDB collection based on the specified filter.
    /// </summary>
    public async Task<long> CountAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName, nameof(collectionName));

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
}