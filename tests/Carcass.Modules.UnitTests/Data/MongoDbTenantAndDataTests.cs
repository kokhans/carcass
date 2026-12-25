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
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Tenancy;
using Carcass.Data.MongoDb.Entities.Abstracts;
using Carcass.Data.MongoDb.EventStores;
using Carcass.Data.MongoDb.Inbox;
using Carcass.Data.MongoDb.Options;
using Carcass.Data.MongoDb.Outbox;
using Carcass.Data.MongoDb.Sessions;
using Carcass.Data.MongoDb.Sessions.Abstracts;
using Carcass.Data.MongoDb.Tenancy;
using Carcass.Data.MongoDb.UnitsOfWork;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Data;

public sealed class MongoDbTenantAndDataTests
{
    [Fact]
    public void GivenTenantSessionFactory_WhenCreatingSessions_ThenShouldSelectDatabaseAndPrefix()
    {
        // Arrange
        TenantDataOptionsProvider provider = new(tenantId => TenantDataOptions.Create(
            tenantId,
            TenantIsolationMode.DatabasePerTenant,
            "mongodb://localhost:27017",
            databaseName: $"db-{tenantId}",
            collectionPrefix: $"{tenantId}_"
        ));
        MongoClient sharedClient = new("mongodb://localhost:27017");
        MongoDbTenantSessionFactory factory = new(provider, _ => sharedClient);

        // Act
        using MongoDbSession tenantA = factory.CreateSession("tenant-a");
        using MongoDbSession tenantB = factory.CreateSession("tenant-b");

        // Assert
        tenantA.Database.DatabaseNamespace.DatabaseName.ShouldBe("db-tenant-a");
        tenantB.Database.DatabaseNamespace.DatabaseName.ShouldBe("db-tenant-b");
        tenantA.CollectionPrefix.ShouldBe("tenant-a_");
        tenantB.CollectionPrefix.ShouldBe("tenant-b_");
    }

    [Fact]
    public void GivenSchemaIsolation_WhenMongoFactoryCreatesSession_ThenShouldThrowNotSupportedException()
    {
        // Arrange
        TenantDataOptionsProvider provider = new(tenantId => TenantDataOptions.Create(
            tenantId,
            TenantIsolationMode.SchemaPerTenant,
            "mongodb://localhost:27017",
            schemaName: "tenant_a"
        ));
        MongoDbTenantSessionFactory factory = new(provider);

        // Act & Assert
        Should.Throw<NotSupportedException>(() => factory.CreateSession("tenant-a"));
    }

    [Fact]
    public async Task GivenTenantSession_WhenCreatingDocument_ThenShouldAssignTenantAuditFieldsAndPrefix()
    {
        // Arrange
        string? collectionName = null;
        TenantDocument? inserted = null;
        Mock<IMongoCollection<TenantDocument>> collectionMock = new();
        collectionMock
            .Setup(collection => collection.InsertOneAsync(
                It.IsAny<TenantDocument>(),
                It.IsAny<InsertOneOptions>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<TenantDocument, InsertOneOptions?, CancellationToken>((document, _, _) => inserted = document)
            .Returns(Task.CompletedTask);
        Mock<IMongoDatabase> databaseMock = new();
        databaseMock.Setup(database => database.GetCollection<TenantDocument>(
                It.IsAny<string>(),
                It.IsAny<MongoCollectionSettings>()
            ))
            .Callback<string, MongoCollectionSettings?>((name, _) => collectionName = name)
            .Returns(collectionMock.Object);
        MongoDbSessionOptions options = new()
        {
            CollectionPrefix = "tenant-a_",
            TenantIdAccessor = new Testing.StaticTenantIdAccessor("tenant-a"),
            UserIdAccessor = new Testing.StaticUserIdAccessor("user-1"),
            TimeProvider = new Testing.FixedTestTimeProvider(new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero))
        };
        using MongoDbSession session = new(new MongoClient("mongodb://localhost:27017"), databaseMock.Object, options);
        TenantDocument document = new() {Id = ObjectId.GenerateNewId(), Name = "item"};

        // Act
        await session.CreateAsync("items", document);

        // Assert
        collectionName.ShouldBe("tenant-a_items");
        inserted.ShouldBeSameAs(document);
        document.TenantId.ShouldBe("tenant-a");
        document.CreatedBy.ShouldBe("user-1");
        document.CreatedAt.ShouldBe(new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc));
        document.UpdatedBy.ShouldBeNull();
    }

    [Fact]
    public async Task GivenTenantSession_WhenQueryingAndUpdating_ThenShouldApplyTenantAndSoftDeleteFilters()
    {
        // Arrange
        FilterDefinition<TenantDocument>? queryFilter = null;
        FilterDefinition<TenantDocument>? updateFilter = null;
        Mock<IAsyncCursor<TenantDocument>> cursorMock = new();
        cursorMock.SetupSequence(cursor => cursor.MoveNextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);
        cursorMock.SetupGet(cursor => cursor.Current).Returns([new TenantDocument {Id = ObjectId.GenerateNewId()}]);

        Mock<IMongoCollection<TenantDocument>> collectionMock = new();
        collectionMock.Setup(collection => collection.FindAsync(
                It.IsAny<FilterDefinition<TenantDocument>>(),
                It.IsAny<FindOptions<TenantDocument, TenantDocument>>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<FilterDefinition<TenantDocument>, FindOptions<TenantDocument, TenantDocument>?, CancellationToken>(
                (filter, _, _) => queryFilter = filter
            )
            .ReturnsAsync(cursorMock.Object);
        collectionMock.Setup(collection => collection.ReplaceOneAsync(
                It.IsAny<FilterDefinition<TenantDocument>>(),
                It.IsAny<TenantDocument>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<FilterDefinition<TenantDocument>, TenantDocument, ReplaceOptions?, CancellationToken>(
                (filter, _, _, _) => updateFilter = filter
            )
            .ReturnsAsync(new ReplaceOneResult.Acknowledged(1, 1, null));

        Mock<IMongoDatabase> databaseMock = new();
        databaseMock.Setup(database => database.GetCollection<TenantDocument>(
                It.IsAny<string>(),
                It.IsAny<MongoCollectionSettings>()
            ))
            .Returns(collectionMock.Object);
        MongoDbSessionOptions options = new()
        {
            CollectionPrefix = "tenant-a_",
            TenantIdAccessor = new Testing.StaticTenantIdAccessor("tenant-a"),
            UserIdAccessor = new Testing.StaticUserIdAccessor("user-1"),
            TimeProvider = new Testing.FixedTestTimeProvider(new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero))
        };
        using MongoDbSession session = new(new MongoClient("mongodb://localhost:27017"), databaseMock.Object, options);

        // Act
        IList<TenantDocument> documents = await session.QueryAsync<TenantDocument>("items");
        TenantDocument updated = documents.Single();
        updated.Name = "updated";
        await session.UpdateAsync("items", updated);

        // Assert
        documents.Count.ShouldBe(1);
        BsonDocument queryBson = queryFilter!.Render(
            new RenderArgs<TenantDocument>(
                BsonSerializer.SerializerRegistry.GetSerializer<TenantDocument>(),
                BsonSerializer.SerializerRegistry
            )
        );
        queryBson.ToString().ShouldContain("TenantId");
        queryBson.ToString().ShouldContain("tenant-a");
        queryBson.ToString().ShouldContain("IsDeleted");
        BsonDocument updateBson = updateFilter!.Render(
            new RenderArgs<TenantDocument>(
                BsonSerializer.SerializerRegistry.GetSerializer<TenantDocument>(),
                BsonSerializer.SerializerRegistry
            )
        );
        updateBson.ToString().ShouldContain("tenant-a");
        updated.UpdatedBy.ShouldBe("user-1");
        updated.UpdatedAt.ShouldBe(new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc));
    }

    [Fact]
    public async Task GivenTenantDocumentWithoutAmbientTenant_WhenQuerying_ThenShouldThrow()
    {
        // Arrange
        Mock<IMongoDatabase> databaseMock = new();
        using MongoDbSession session = new(
            new MongoClient("mongodb://localhost:27017"),
            databaseMock.Object,
            new MongoDbSessionOptions {TenantIdAccessor = new Testing.StaticTenantIdAccessor(null)}
        );

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() => session.QueryAsync<TenantDocument>("items"));
    }

    [Fact]
    public async Task GivenMongoEventStore_WhenAppendingAndLoading_ThenShouldHandleConcurrency()
    {
        // Arrange
        List<EventDocument> existing = [];
        List<EventDocument> created = [];
        Mock<IMongoDbSession> sessionMock = new();
        sessionMock.Setup(session => session.QueryAsync<EventDocument>(
                It.IsAny<string>(),
                It.IsAny<Expression<Func<EventDocument, bool>>>(),
                It.IsAny<CancellationToken>()
            ))
            .ReturnsAsync(() => existing.ToList());
        sessionMock.Setup(session => session.CreateAsync(
                It.IsAny<string>(),
                It.IsAny<EventDocument>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<string, EventDocument, CancellationToken>((_, document, _) => created.Add(document))
            .Returns(Task.CompletedTask);
        MongoDbEventStore store = new(sessionMock.Object, new Testing.StaticTenantIdAccessor("tenant-a"));
        Guid aggregateId = Guid.NewGuid();
        DateTime occurredAt = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);

        // Act
        long version = await store.AppendEventsAsync(
            "Order",
            aggregateId,
            -1,
            [
                new StoredEvent {EventType = "One", Payload = "one", OccurredAt = occurredAt},
                new StoredEvent {EventType = "Two", Payload = "two", OccurredAt = occurredAt}
            ]
        );
        existing.AddRange(created);
        IReadOnlyList<StoredEvent> loaded = await store.LoadEventsAsync("Order", aggregateId, 1);

        // Assert
        version.ShouldBe(1);
        created.Count.ShouldBe(2);
        created[0].TenantId.ShouldBe("tenant-a");
        loaded.Count.ShouldBe(1);
        loaded[0].Version.ShouldBe(1);
        await Should.ThrowAsync<EventStreamConcurrencyException>(() =>
            store.AppendEventsAsync(
                "Order",
                aggregateId,
                0,
                [new StoredEvent {EventType = "Conflict", Payload = "conflict", OccurredAt = occurredAt}]
            )
        );
    }

    [Fact]
    public async Task GivenMongoOutboxStore_WhenAddingAndMarkingFailed_ThenShouldPersistAndUpdate()
    {
        // Arrange
        List<OutboxDocument> documents = [];
        List<OutboxDocument> updated = [];
        Mock<IMongoDbSession> sessionMock = new();
        sessionMock.Setup(session => session.CreateAsync(
                It.IsAny<string>(),
                It.IsAny<OutboxDocument>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<string, OutboxDocument, CancellationToken>((_, document, _) => documents.Add(document))
            .Returns(Task.CompletedTask);
        sessionMock.Setup(session => session.QueryAsync<OutboxDocument>(
                It.IsAny<string>(),
                It.IsAny<Expression<Func<OutboxDocument, bool>>>(),
                It.IsAny<CancellationToken>()
            ))
            .ReturnsAsync(() => documents.ToList());
        sessionMock.Setup(session => session.UpdateAsync(
                It.IsAny<string>(),
                It.IsAny<OutboxDocument>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<string, OutboxDocument, CancellationToken>((_, document, _) => updated.Add(document))
            .Returns(Task.CompletedTask);
        MongoDbOutboxStore store = new(sessionMock.Object);
        OutboxMessage message = new()
        {
            Type = "test",
            Payload = "payload",
            TenantId = "tenant-a",
            OccurredAt = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc)
        };

        // Act
        await store.AddAsync(message);
        IReadOnlyList<OutboxMessage> pending = await store.GetPendingAsync(10, message.OccurredAt);
        await store.MarkFailedAsync(message.Id, "failed", message.OccurredAt.AddMinutes(1));
        int attemptsAfterFailure = updated.Single().Attempts;
        string? errorAfterFailure = updated.Single().LastError;
        await store.MarkProcessedAsync(message.Id, message.OccurredAt.AddMinutes(2));

        // Assert
        pending.Count.ShouldBe(1);
        documents.Single().MessageId.ShouldBe(message.Id);
        attemptsAfterFailure.ShouldBe(1);
        errorAfterFailure.ShouldBe("failed");
        updated[1].ProcessedAt.ShouldBe(message.OccurredAt.AddMinutes(2));
    }

    [Fact]
    public async Task GivenMongoInboxStore_WhenHandlingDuplicates_ThenShouldReturnExistingState()
    {
        // Arrange
        List<InboxDocument> documents = [];
        Mock<IMongoDbSession> sessionMock = new();
        sessionMock.Setup(session => session.QueryAsync<InboxDocument>(
                It.IsAny<string>(),
                It.IsAny<Expression<Func<InboxDocument, bool>>>(),
                It.IsAny<CancellationToken>()
            ))
            .ReturnsAsync(() => documents.ToList());
        sessionMock.Setup(session => session.CreateAsync(
                It.IsAny<string>(),
                It.IsAny<InboxDocument>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback<string, InboxDocument, CancellationToken>((_, document, _) => documents.Add(document))
            .Returns(Task.CompletedTask);
        MongoDbInboxStore store = new(sessionMock.Object);
        MongoDbInboxStore first = store;

        // Act
        bool firstAttempt = await first.TryBeginProcessingAsync("message-1", "tenant-a");
        bool duplicateAttempt = await first.TryBeginProcessingAsync("message-1", "tenant-a");
        await first.MarkProcessedAsync("message-1");
        documents.Clear();

        // Assert
        firstAttempt.ShouldBeTrue();
        duplicateAttempt.ShouldBeFalse();
    }

    [Fact]
    public async Task GivenMongoUnitOfWork_WhenTransactionsRun_ThenShouldExposeTransactionState()
    {
        // Arrange
        BsonDocument? transactionId = null;
        Mock<IMongoDbSession> sessionMock = new();
        sessionMock.SetupGet(session => session.TransactionId).Returns(() => transactionId);
        sessionMock.Setup(session => session.BeginTransactionAsync(
                It.IsAny<ClientSessionOptions?>(),
                It.IsAny<TransactionOptions?>(),
                It.IsAny<CancellationToken>()
            ))
            .Callback(() => transactionId = new BsonDocument("id", 1))
            .Returns(Task.CompletedTask);
        sessionMock.Setup(session => session.CommitTransactionAsync(It.IsAny<CancellationToken>()))
            .Callback(() => transactionId = null)
            .Returns(Task.CompletedTask);
        using MongoDbUnitOfWork unitOfWork = new(sessionMock.Object);

        // Act
        await unitOfWork.BeginTransactionAsync();
        Guid? observedTransactionId = unitOfWork.TransactionId;
        bool active = unitOfWork.HasActiveTransaction;
        await unitOfWork.CommitTransactionAsync();

        // Assert
        active.ShouldBeTrue();
        observedTransactionId.ShouldNotBeNull();
        unitOfWork.TransactionId.ShouldBeNull();
        (await unitOfWork.SaveChangesAsync()).ShouldBe(0);
    }

    public sealed class TenantDocument : IIdentifiableDocument, ITenantifiableDocument, IMongoDbAuditableDocument, ISoftDeletableDocument
    {
        public ObjectId Id { get; set; }
        public string? TenantId { get; set; }
        public string? Name { get; set; }
        public bool IsDeleted { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}