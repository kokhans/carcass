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
using Moq;
using MongoDB.Bson;
using MongoDB.Driver;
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
        Mock<IAsyncCursor<SoftDocument>> cursorMock = new();
        cursorMock.SetupSequence(cursor => cursor.MoveNextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);
        cursorMock.SetupGet(cursor => cursor.Current)
            .Returns([new SoftDocument { Id = ObjectId.GenerateNewId(), Name = "active" }]);

        Mock<IMongoCollection<SoftDocument>> collectionMock = new();
        collectionMock.Setup(collection => collection.FindAsync(
                It.IsAny<FilterDefinition<SoftDocument>>(),
                It.IsAny<FindOptions<SoftDocument, SoftDocument>>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<FilterDefinition<SoftDocument>, FindOptions<SoftDocument, SoftDocument>?, CancellationToken>(
                (filter, _, _) => capturedFilter = filter
            )
            .ReturnsAsync(cursorMock.Object);

        Mock<IMongoDatabase> databaseMock = CreateDatabaseMock(collectionMock);
        using MongoDbSession session = CreateSession(databaseMock.Object);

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
        Mock<IMongoCollection<SoftDocument>> collectionMock = new();
        collectionMock.Setup(collection => collection.CountDocumentsAsync(
                It.IsAny<FilterDefinition<SoftDocument>>(),
                It.IsAny<CountOptions>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<FilterDefinition<SoftDocument>, CountOptions?, CancellationToken>(
                (filter, _, _) => capturedFilter = filter
            )
            .ReturnsAsync(2L);

        Mock<IMongoDatabase> databaseMock = CreateDatabaseMock(collectionMock);
        using MongoDbSession session = CreateSession(databaseMock.Object);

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
        Mock<IClientSessionHandle> sessionHandleMock = CreateClientSessionHandleMock();
        Mock<IAsyncCursor<TestDocument>> cursorMock = new();
        cursorMock.Setup(cursor => cursor.MoveNextAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Mock<IMongoCollection<TestDocument>> collectionMock = new();
        collectionMock.Setup(collection => collection.FindAsync(
                sessionHandleMock.Object,
                It.IsAny<FilterDefinition<TestDocument>>(),
                It.IsAny<FindOptions<TestDocument, TestDocument>>(),
                It.IsAny<CancellationToken>()
            ))
            .ReturnsAsync(cursorMock.Object);

        Mock<IMongoDatabase> databaseMock = CreateDatabaseMock(collectionMock);
        using MongoDbSession session = CreateSession(databaseMock.Object);
        SetActiveTransaction(session, sessionHandleMock.Object, new BsonDocument("id", 1));

        // Act
        await session.QueryAsync<TestDocument>("tests");

        // Assert
        collectionMock.Verify(collection => collection.FindAsync(
            sessionHandleMock.Object,
            It.IsAny<FilterDefinition<TestDocument>>(),
            It.IsAny<FindOptions<TestDocument, TestDocument>>(),
            It.IsAny<CancellationToken>()
        ), Times.Once);
    }

    [Fact]
    public async Task GivenMissingDocument_WhenUpdating_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        Mock<IMongoCollection<TestDocument>> collectionMock = new();
        collectionMock.Setup(collection => collection.ReplaceOneAsync(
                It.IsAny<FilterDefinition<TestDocument>>(),
                It.IsAny<TestDocument>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()
            ))
            .ReturnsAsync(new ReplaceOneResult.Acknowledged(0, 0, null));

        Mock<IMongoDatabase> databaseMock = CreateDatabaseMock(collectionMock);
        using MongoDbSession session = CreateSession(databaseMock.Object);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() =>
            session.UpdateAsync("tests", new TestDocument { Id = ObjectId.GenerateNewId() })
        );
    }

    [Fact]
    public async Task GivenMissingDocument_WhenDeleting_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        Mock<IMongoCollection<TestDocument>> collectionMock = new();
        collectionMock.Setup(collection => collection.DeleteOneAsync(
                It.IsAny<FilterDefinition<TestDocument>>(),
                It.IsAny<CancellationToken>()
            ))
            .ReturnsAsync(new DeleteResult.Acknowledged(0));

        Mock<IMongoDatabase> databaseMock = CreateDatabaseMock(collectionMock);
        using MongoDbSession session = CreateSession(databaseMock.Object);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() =>
            session.DeleteAsync<TestDocument>("tests", ObjectId.GenerateNewId())
        );
    }

    [Fact]
    public async Task GivenActiveTransaction_WhenRolledBack_ThenShouldAbortDisposeAndClearState()
    {
        // Arrange
        Mock<IClientSessionHandle> sessionHandleMock = CreateClientSessionHandleMock();
        Mock<IMongoDatabase> databaseMock = new();
        using MongoDbSession session = new(new MongoClient("mongodb://localhost:27017"), databaseMock.Object);
        SetActiveTransaction(session, sessionHandleMock.Object, new BsonDocument("id", 1));

        // Act
        await session.RollbackTransactionAsync();

        // Assert
        session.TransactionId.ShouldBeNull();
        sessionHandleMock.Verify(handle => handle.AbortTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        sessionHandleMock.Verify(handle => handle.Dispose(), Times.Once);
    }

    [Fact]
    public async Task GivenActiveTransaction_WhenCommitted_ThenShouldCommitDisposeAndClearState()
    {
        // Arrange
        Mock<IClientSessionHandle> sessionHandleMock = CreateClientSessionHandleMock();
        Mock<IMongoDatabase> databaseMock = new();
        using MongoDbSession session = new(new MongoClient("mongodb://localhost:27017"), databaseMock.Object);
        SetActiveTransaction(session, sessionHandleMock.Object, new BsonDocument("id", 1));

        // Act
        await session.CommitTransactionAsync();

        // Assert
        session.TransactionId.ShouldBeNull();
        sessionHandleMock.Verify(
            handle => handle.CommitTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
        sessionHandleMock.Verify(handle => handle.Dispose(), Times.Once);
    }

    private static Mock<IMongoDatabase> CreateDatabaseMock<TDocument>(Mock<IMongoCollection<TDocument>> collectionMock)
    {
        Mock<IMongoDatabase> databaseMock = new();
        databaseMock.Setup(database => database.GetCollection<TDocument>(
                It.IsAny<string>(),
                It.IsAny<MongoCollectionSettings>()
            ))
            .Returns(collectionMock.Object);

        return databaseMock;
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

    private static Mock<IClientSessionHandle> CreateClientSessionHandleMock()
    {
        Mock<IClientSessionHandle> sessionHandleMock = new();
        sessionHandleMock
            .Setup(handle => handle.CommitTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        sessionHandleMock
            .Setup(handle => handle.AbortTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return sessionHandleMock;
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