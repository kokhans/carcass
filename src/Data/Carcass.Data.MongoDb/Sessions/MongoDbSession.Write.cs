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
using MongoDB.Bson;
using MongoDB.Driver;

namespace Carcass.Data.MongoDb.Sessions;

public sealed partial class MongoDbSession
{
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
    ///     Asynchronously creates a document in the specified collection within the MongoDB database.
    /// </summary>
    public async Task CreateAsync<TDocument>(
        string collectionName,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentVerifier.NotNull(collectionName, nameof(collectionName));
        ArgumentVerifier.NotNull(document, nameof(document));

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

        ArgumentVerifier.NotNull(document, nameof(document));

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

        ArgumentVerifier.NotNull(collectionName, nameof(collectionName));
        ArgumentVerifier.NotNull(document, nameof(document));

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

        ArgumentVerifier.NotNull(document, nameof(document));

        await UpdateAsync(typeof(TDocument).Name, document, cancellationToken);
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

        ArgumentVerifier.NotNull(collectionName, nameof(collectionName));
        ArgumentVerifier.NotNull(id, nameof(id));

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

        ArgumentVerifier.NotNull(id, nameof(id));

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

        ArgumentVerifier.NotNull(collectionName, nameof(collectionName));
        ArgumentVerifier.NotDefault(id, nameof(id));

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

        ArgumentVerifier.NotDefault(id, nameof(id));

        await DeleteAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);
    }
}