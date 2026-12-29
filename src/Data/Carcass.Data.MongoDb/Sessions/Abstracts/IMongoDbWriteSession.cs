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
using Carcass.Data.MongoDb.Entities.Abstracts;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Carcass.Data.MongoDb.Sessions.Abstracts;

/// <summary>
///     Defines write operations for a MongoDB session.
/// </summary>
public interface IMongoDbWriteSession
{
    /// <summary>
    ///     Creates a new document in the specified collection asynchronously.
    /// </summary>
    Task CreateAsync<TDocument>(
        string collectionName,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Inserts a document into the default collection for its type.
    /// </summary>
    Task CreateAsync<TDocument>(TDocument document, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Updates an existing document in the specified collection.
    /// </summary>
    Task UpdateAsync<TDocument>(
        string collectionName,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Updates an existing document in the default collection for its type.
    /// </summary>
    Task UpdateAsync<TDocument>(TDocument document, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Replaces a document only when it matches the specified filter.
    /// </summary>
    /// <param name="collectionName">The collection name.</param>
    /// <param name="filter">The conditional filter that must match.</param>
    /// <param name="document">The replacement document.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns><c>true</c> when a matching document was replaced; otherwise, false.</returns>
    Task<bool> TryReplaceAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>> filter,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Deletes a document from the specified collection using its string identifier.
    /// </summary>
    Task DeleteAsync<TDocument>(string collectionName, string id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Deletes a document from the default collection using its string identifier.
    /// </summary>
    Task DeleteAsync<TDocument>(string id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Deletes a document from the specified collection using its <see cref="ObjectId" />.
    /// </summary>
    Task DeleteAsync<TDocument>(string collectionName, ObjectId id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Deletes a document from the default collection using its <see cref="ObjectId" />.
    /// </summary>
    Task DeleteAsync<TDocument>(ObjectId id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Ensures an index exists for a collection.
    /// </summary>
    Task EnsureIndexAsync<TDocument>(
        string collectionName,
        IndexKeysDefinition<TDocument> keys,
        CreateIndexOptions? options = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;
}