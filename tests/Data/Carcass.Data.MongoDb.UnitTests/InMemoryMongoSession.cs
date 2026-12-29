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
using Carcass.Data.Core.Sessions.Abstracts;
using Carcass.Data.MongoDb.Entities.Abstracts;
using Carcass.Data.MongoDb.Sessions.Abstracts;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace Carcass.Data.MongoDb.UnitTests;

internal sealed class InMemoryMongoSession : IMongoDbSession
{
    private readonly Dictionary<(Type Type, string Collection), List<object>> _collections = new();
    private Dictionary<(Type Type, string Collection), List<object>>? _snapshot;

    public List<CapturedIndex> EnsuredIndexes { get; } = [];

    public BsonDocument? TransactionId { get; private set; }

    public bool HasActiveTransaction => TransactionId is not null;

    public Task BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        BeginTransactionAsync(null, null, cancellationToken);

    public Task BeginTransactionAsync(
        ClientSessionOptions? clientSessionOptions,
        TransactionOptions? transactionOptions,
        CancellationToken cancellationToken = default
    )
    {
        if (_snapshot is not null)
            throw new InvalidOperationException("A transaction is already started.");

        _snapshot = _collections.ToDictionary(
            pair => pair.Key,
            pair => new List<object>(pair.Value)
        );
        TransactionId = new BsonDocument("id", Guid.NewGuid().ToString("N"));
        return Task.CompletedTask;
    }

    public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_snapshot is null)
            throw new InvalidOperationException("The transaction is not started.");

        _snapshot = null;
        TransactionId = null;
        return Task.CompletedTask;
    }

    public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_snapshot is null)
            throw new InvalidOperationException("The transaction is not started.");

        _collections.Clear();
        foreach (KeyValuePair<(Type Type, string Collection), List<object>> pair in _snapshot)
            _collections[pair.Key] = new List<object>(pair.Value);
        _snapshot = null;
        TransactionId = null;
        return Task.CompletedTask;
    }

    public Task<TDocument?> GetByIdAsync<TDocument>(
        string collectionName,
        string id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        if (!ObjectId.TryParse(id, out ObjectId objectId))
            throw new ArgumentException($"Invalid MongoDB ObjectId: '{id}'.", nameof(id));

        return GetByIdAsync<TDocument>(collectionName, objectId, cancellationToken);
    }

    public Task<TDocument?> GetByIdAsync<TDocument>(
        string id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        GetByIdAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);

    public Task<TDocument?> GetByIdAsync<TDocument>(
        string collectionName,
        ObjectId id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        TDocument? document = GetObjects<TDocument>(collectionName)
            .Cast<TDocument>()
            .SingleOrDefault(item => item.Id == id);
        return Task.FromResult(document);
    }

    public Task<TDocument?> GetByIdAsync<TDocument>(
        ObjectId id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        GetByIdAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);

    public Task<IList<TDocument>> QueryAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        IEnumerable<TDocument> query = GetObjects<TDocument>(collectionName).Cast<TDocument>();
        if (filter is not null)
            query = query.Where(filter.Compile());

        return Task.FromResult<IList<TDocument>>(query.ToList());
    }

    public Task<IList<TDocument>> QueryAsync<TDocument>(
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        QueryAsync(typeof(TDocument).Name, filter, cancellationToken);

    public Task<IList<TDocument>> QueryOrderedAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter,
        Expression<Func<TDocument, object>> orderBy,
        bool descending = false,
        int? limit = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        IEnumerable<TDocument> query = GetObjects<TDocument>(collectionName).Cast<TDocument>();
        if (filter is not null)
            query = query.Where(filter.Compile());

        Func<TDocument, object> selector = orderBy.Compile();
        IEnumerable<TDocument> ordered = descending
            ? query.OrderByDescending(selector, Comparer<object>.Default)
            : query.OrderBy(selector, Comparer<object>.Default);
        if (limit.HasValue)
            ordered = ordered.Take(limit.Value);

        return Task.FromResult<IList<TDocument>>(ordered.ToList());
    }

    public Task<long> CountAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        QueryAsync(collectionName, filter, cancellationToken)
            .ContinueWith(task => (long) task.Result.Count, TaskScheduler.Default);

    public Task<long> CountAsync<TDocument>(
        Expression<Func<TDocument, bool>>? filter = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        CountAsync(typeof(TDocument).Name, filter, cancellationToken);

    public Task CreateAsync<TDocument>(
        string collectionName,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        GetObjects<TDocument>(collectionName).Add(document);
        return Task.CompletedTask;
    }

    public Task CreateAsync<TDocument>(
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        CreateAsync(typeof(TDocument).Name, document, cancellationToken);

    public Task UpdateAsync<TDocument>(
        string collectionName,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        List<object> list = GetObjects<TDocument>(collectionName);
        int index = list.FindIndex(item => item is TDocument existing && existing.Id == document.Id);
        if (index < 0)
            throw new InvalidOperationException(
                $"Document with id '{document.Id}' was not found in collection '{collectionName}'."
            );

        list[index] = document;
        return Task.CompletedTask;
    }

    public Task UpdateAsync<TDocument>(
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        UpdateAsync(typeof(TDocument).Name, document, cancellationToken);

    public Task<bool> TryReplaceAsync<TDocument>(
        string collectionName,
        Expression<Func<TDocument, bool>> filter,
        TDocument document,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        List<object> list = GetObjects<TDocument>(collectionName);
        Func<TDocument, bool> predicate = filter.Compile();
        int index = list.FindIndex(item => item is TDocument existing && predicate(existing));
        if (index < 0)
            return Task.FromResult(false);

        list[index] = document;
        return Task.FromResult(true);
    }

    public Task DeleteAsync<TDocument>(
        string collectionName,
        string id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        if (!ObjectId.TryParse(id, out ObjectId objectId))
            throw new ArgumentException($"Invalid MongoDB ObjectId: '{id}'.", nameof(id));

        return DeleteAsync<TDocument>(collectionName, objectId, cancellationToken);
    }

    public Task DeleteAsync<TDocument>(
        string id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        DeleteAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);

    public Task DeleteAsync<TDocument>(
        string collectionName,
        ObjectId id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        List<object> list = GetObjects<TDocument>(collectionName);
        int removed = list.RemoveAll(item => item is TDocument existing && existing.Id == id);
        if (removed == 0)
            throw new InvalidOperationException(
                $"Document with id '{id}' was not found in collection '{collectionName}'."
            );

        return Task.CompletedTask;
    }

    public Task DeleteAsync<TDocument>(
        ObjectId id,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument =>
        DeleteAsync<TDocument>(typeof(TDocument).Name, id, cancellationToken);

    public Task EnsureIndexAsync<TDocument>(
        string collectionName,
        IndexKeysDefinition<TDocument> keys,
        CreateIndexOptions? options = null,
        CancellationToken cancellationToken = default
    ) where TDocument : class, IIdentifiableDocument
    {
        BsonDocument rendered = keys.Render(
            new RenderArgs<TDocument>(
                BsonSerializer.SerializerRegistry.GetSerializer<TDocument>(),
                BsonSerializer.SerializerRegistry
            )
        );
        EnsuredIndexes.Add(
            new CapturedIndex(collectionName, options?.Name, rendered.ToString())
        );
        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync() =>
        ValueTask.CompletedTask;

    private List<object> GetObjects<TDocument>(string collectionName)
        where TDocument : class, IIdentifiableDocument
    {
        (Type, string) key = (typeof(TDocument), collectionName);
        if (!_collections.TryGetValue(key, out List<object>? collection))
        {
            collection = [];
            _collections.Add(key, collection);
        }

        return collection;
    }

    internal sealed record CapturedIndex(string CollectionName, string? Name, string Keys);
}