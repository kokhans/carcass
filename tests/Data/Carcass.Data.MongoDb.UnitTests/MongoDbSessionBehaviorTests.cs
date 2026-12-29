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

using System.Reflection;
using Carcass.Data.Core.Entities.Abstracts;
using Carcass.Data.MongoDb.Entities.Abstracts;
using Carcass.Data.MongoDb.Sessions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Carcass.Data.MongoDb.UnitTests;

public sealed class MongoDbSessionBehaviorTests
{
    [Fact]
    public async Task GivenSoftDeletableDocument_WhenQuerying_ThenShouldApplyIsDeletedFilter()
    {
        // Arrange
        FilterDefinition<SoftDocument>? capturedFilter = null;
        IAsyncCursor<SoftDocument> cursor = Substitute.For<IAsyncCursor<SoftDocument>>();
        int moveNextCalls = 0;
        cursor.MoveNextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(Interlocked.Increment(ref moveNextCalls) == 1));
        cursor.Current.Returns([new SoftDocument { Id = ObjectId.GenerateNewId(), Name = "active" }]);

        IMongoCollection<SoftDocument> collection = Substitute.For<IMongoCollection<SoftDocument>>();
        collection.FindAsync(
                Arg.Do<FilterDefinition<SoftDocument>>(filter => capturedFilter = filter),
                Arg.Any<FindOptions<SoftDocument, SoftDocument>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult(cursor));

        IMongoDatabase database = CreateDatabase(collection);
        using MongoDbSession session = CreateSession(database);

        // Act
        IList<SoftDocument> documents = await session.QueryAsync<SoftDocument>("soft");

        // Assert
        documents.Count.ShouldBe(1);
        capturedFilter.ShouldNotBeNull();
        capturedFilter.GetType().Name.ShouldContain("AndFilterDefinition");
    }

    [Fact]
    public async Task GivenSoftDeletableDocument_WhenCounting_ThenShouldApplyIsDeletedFilter()
    {
        // Arrange
        FilterDefinition<SoftDocument>? capturedFilter = null;
        IMongoCollection<SoftDocument> collection = Substitute.For<IMongoCollection<SoftDocument>>();
        collection.CountDocumentsAsync(
                Arg.Do<FilterDefinition<SoftDocument>>(filter => capturedFilter = filter),
                Arg.Any<CountOptions>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult(2L));

        IMongoDatabase database = CreateDatabase(collection);
        using MongoDbSession session = CreateSession(database);

        // Act
        long count = await session.CountAsync<SoftDocument>("soft");

        // Assert
        count.ShouldBe(2);
        capturedFilter.ShouldNotBeNull();
        capturedFilter.GetType().Name.ShouldContain("AndFilterDefinition");
    }

    [Fact]
    public async Task GivenActiveSession_WhenQuerying_ThenShouldPassSessionHandleToFindAsync()
    {
        // Arrange
        IClientSessionHandle sessionHandle = CreateClientSessionHandle();
        IAsyncCursor<TestDocument> cursor = Substitute.For<IAsyncCursor<TestDocument>>();
        cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(false));

        IMongoCollection<TestDocument> collection = Substitute.For<IMongoCollection<TestDocument>>();
        collection.FindAsync(
                sessionHandle,
                Arg.Any<FilterDefinition<TestDocument>>(),
                Arg.Any<FindOptions<TestDocument, TestDocument>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult(cursor));

        IMongoDatabase database = CreateDatabase(collection);
        using MongoDbSession session = CreateSession(database);
        SetActiveTransaction(session, sessionHandle, new BsonDocument("id", 1));

        // Act
        await session.QueryAsync<TestDocument>("tests");

        // Assert
        _ = collection.Received(1).FindAsync(
            sessionHandle,
            Arg.Any<FilterDefinition<TestDocument>>(),
            Arg.Any<FindOptions<TestDocument, TestDocument>>(),
            Arg.Any<CancellationToken>()
        );
    }

    [Fact]
    public async Task GivenOrderedQuery_WhenExecuting_ThenShouldPassSortAndLimitToDatabase()
    {
        // Arrange
        FindOptions<TestDocument, TestDocument>? capturedOptions = null;
        IAsyncCursor<TestDocument> cursor = Substitute.For<IAsyncCursor<TestDocument>>();
        int moveNextCalls = 0;
        cursor.MoveNextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(Interlocked.Increment(ref moveNextCalls) == 1));
        cursor.Current.Returns([new TestDocument { Id = ObjectId.GenerateNewId(), Name = "alpha" }]);

        IMongoCollection<TestDocument> collection = Substitute.For<IMongoCollection<TestDocument>>();
        collection.FindAsync(
                Arg.Any<FilterDefinition<TestDocument>>(),
                Arg.Do<FindOptions<TestDocument, TestDocument>>(options => capturedOptions = options),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult(cursor));
        IMongoDatabase database = CreateDatabase(collection);
        using MongoDbSession session = CreateSession(database);

        // Act
        IList<TestDocument> documents = await session.QueryOrderedAsync<TestDocument>(
            "tests",
            document => document.Name != null,
            document => document.Name!,
            descending: true,
            limit: 7
        );

        // Assert
        documents.Count.ShouldBe(1);
        capturedOptions.ShouldNotBeNull();
        capturedOptions.Limit.ShouldBe(7);
        capturedOptions.Sort.ShouldNotBeNull();
        BsonDocument sort = capturedOptions.Sort.Render(
            new RenderArgs<TestDocument>(
                BsonSerializer.SerializerRegistry.GetSerializer<TestDocument>(),
                BsonSerializer.SerializerRegistry
            )
        );
        sort.ToString().ShouldContain("Name");
        sort.ToString().ShouldContain("-1");
    }

    [Fact]
    public async Task GivenConditionalReplace_WhenNoDocumentMatches_ThenShouldReturnFalse()
    {
        // Arrange
        FilterDefinition<TestDocument>? capturedFilter = null;
        IMongoCollection<TestDocument> collection = Substitute.For<IMongoCollection<TestDocument>>();
        collection.ReplaceOneAsync(
                Arg.Do<FilterDefinition<TestDocument>>(filter => capturedFilter = filter),
                Arg.Any<TestDocument>(),
                Arg.Any<ReplaceOptions>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult<ReplaceOneResult>(new ReplaceOneResult.Acknowledged(0, 0, null)));
        IMongoDatabase database = CreateDatabase(collection);
        using MongoDbSession session = CreateSession(database);
        ObjectId id = ObjectId.GenerateNewId();

        // Act
        bool replaced = await session.TryReplaceAsync<TestDocument>(
            "tests",
            document => document.Id == id && document.Name == "match",
            new TestDocument { Id = id, Name = "next" }
        );

        // Assert
        replaced.ShouldBeFalse();
        capturedFilter.ShouldNotBeNull();
        BsonDocument filter = capturedFilter.Render(
            new RenderArgs<TestDocument>(
                BsonSerializer.SerializerRegistry.GetSerializer<TestDocument>(),
                BsonSerializer.SerializerRegistry
            )
        );
        filter.ToString().ShouldContain("Name");
    }

    [Fact]
    public async Task GivenMissingDocument_WhenUpdating_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        IMongoCollection<TestDocument> collection = Substitute.For<IMongoCollection<TestDocument>>();
        collection.ReplaceOneAsync(
                Arg.Any<FilterDefinition<TestDocument>>(),
                Arg.Any<TestDocument>(),
                Arg.Any<ReplaceOptions>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult<ReplaceOneResult>(new ReplaceOneResult.Acknowledged(0, 0, null)));

        IMongoDatabase database = CreateDatabase(collection);
        using MongoDbSession session = CreateSession(database);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() =>
            session.UpdateAsync("tests", new TestDocument { Id = ObjectId.GenerateNewId() })
        );
    }

    [Fact]
    public async Task GivenMissingDocument_WhenDeleting_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        IMongoCollection<TestDocument> collection = Substitute.For<IMongoCollection<TestDocument>>();
        collection.DeleteOneAsync(
                Arg.Any<FilterDefinition<TestDocument>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult<DeleteResult>(new DeleteResult.Acknowledged(0)));

        IMongoDatabase database = CreateDatabase(collection);
        using MongoDbSession session = CreateSession(database);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() =>
            session.DeleteAsync<TestDocument>("tests", ObjectId.GenerateNewId())
        );
    }

    [Fact]
    public async Task GivenActiveTransaction_WhenRolledBack_ThenShouldAbortDisposeAndClearState()
    {
        // Arrange
        IClientSessionHandle sessionHandle = CreateClientSessionHandle();
        IMongoDatabase database = Substitute.For<IMongoDatabase>();
        using MongoDbSession session = new(new MongoClient("mongodb://localhost:27017"), database);
        SetActiveTransaction(session, sessionHandle, new BsonDocument("id", 1));

        // Act
        await session.RollbackTransactionAsync();

        // Assert
        session.TransactionId.ShouldBeNull();
        _ = sessionHandle.Received(1).AbortTransactionAsync(Arg.Any<CancellationToken>());
        sessionHandle.Received(1).Dispose();
    }

    [Fact]
    public async Task GivenActiveTransaction_WhenCommitted_ThenShouldCommitDisposeAndClearState()
    {
        // Arrange
        IClientSessionHandle sessionHandle = CreateClientSessionHandle();
        IMongoDatabase database = Substitute.For<IMongoDatabase>();
        using MongoDbSession session = new(new MongoClient("mongodb://localhost:27017"), database);
        SetActiveTransaction(session, sessionHandle, new BsonDocument("id", 1));

        // Act
        await session.CommitTransactionAsync();

        // Assert
        session.TransactionId.ShouldBeNull();
        _ = sessionHandle.Received(1).CommitTransactionAsync(Arg.Any<CancellationToken>());
        sessionHandle.Received(1).Dispose();
    }

    private static IMongoDatabase CreateDatabase<TDocument>(IMongoCollection<TDocument> collection)
    {
        IMongoDatabase database = Substitute.For<IMongoDatabase>();
        database.GetCollection<TDocument>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>())
            .Returns(collection);

        return database;
    }

    private static MongoDbSession CreateSession(IMongoDatabase database) =>
        new(new MongoClient("mongodb://localhost:27017"), database);

    private static void SetActiveTransaction(
        MongoDbSession session,
        IClientSessionHandle sessionHandle,
        BsonDocument transactionId
    )
    {
        BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(MongoDbSession)
            .GetField("_clientSessionHandle", flags)!
            .SetValue(session, sessionHandle);
        typeof(MongoDbSession)
            .GetProperty(nameof(MongoDbSession.TransactionId))!
            .SetValue(session, transactionId);
    }

    private static IClientSessionHandle CreateClientSessionHandle()
    {
        IClientSessionHandle sessionHandle = Substitute.For<IClientSessionHandle>();
        sessionHandle.CommitTransactionAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        sessionHandle.AbortTransactionAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        return sessionHandle;
    }

    public sealed class TestDocument : IIdentifiableDocument
    {
        public ObjectId Id { get; set; }
        public string? Name { get; set; }
    }

    public sealed class SoftDocument : IIdentifiableDocument, ISoftDeletableDocument
    {
        public ObjectId Id { get; set; }
        public string? Name { get; set; }
        public bool IsDeleted { get; set; }
    }
}