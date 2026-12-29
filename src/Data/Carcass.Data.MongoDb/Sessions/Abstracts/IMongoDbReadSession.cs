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

namespace Carcass.Data.MongoDb.Sessions.Abstracts;

/// <summary>
///     Defines read operations for a MongoDB session.
/// </summary>
public interface IMongoDbReadSession
{
    /// <summary>
    ///     Retrieves a document of the specified type from the given collection by string identifier.
    /// </summary>
    Task<TDocument?> GetByIdAsync<TDocument>(
        string collectionName,
        string id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Retrieves a document of the specified type from the default collection by string identifier.
    /// </summary>
    Task<TDocument?> GetByIdAsync<TDocument>(string id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Retrieves a document of the specified type from the given collection by <see cref="ObjectId" />.
    /// </summary>
    Task<TDocument?> GetByIdAsync<TDocument>(
        string collectionName,
        ObjectId id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Retrieves a document of the specified type from the default collection by <see cref="ObjectId" />.
    /// </summary>
    Task<TDocument?> GetByIdAsync<TDocument>(ObjectId id, CancellationToken cancellationToken = default)
        where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Queries documents from the specified collection.
    /// </summary>
    Task<IList<TDocument>> QueryAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Queries documents from the default collection for the document type.
    /// </summary>
    Task<IList<TDocument>> QueryAsync<TDocument>(
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Queries documents from the specified collection with database-side ordering and limiting.
    /// </summary>
    /// <param name="collectionName">The collection name.</param>
    /// <param name="filter">The optional document filter.</param>
    /// <param name="orderBy">The document property used for ordering.</param>
    /// <param name="descending">Whether to order descending.</param>
    /// <param name="limit">The optional maximum number of documents.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The matching documents.</returns>
    Task<IList<TDocument>> QueryOrderedAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter,
        Expression<Func<TDocument, object>> orderBy,
        bool descending = false,
        int? limit = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Counts documents in the specified collection matching the filter.
    /// </summary>
    Task<long> CountAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;

    /// <summary>
    ///     Counts documents in the default collection matching the filter.
    /// </summary>
    Task<long> CountAsync<TDocument>(
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument;
}