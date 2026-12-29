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
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Data.MongoDb.UnitTests;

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
        IMongoCollection<TenantDocument> collection = Substitute.For<IMongoCollection<TenantDocument>>();
        collection.InsertOneAsync(
                Arg.Do<TenantDocument>(document => inserted = document),
                Arg.Any<InsertOneOptions>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.CompletedTask);
        IMongoDatabase database = Substitute.For<IMongoDatabase>();
        database.GetCollection<TenantDocument>(
                Arg.Do<string>(name => collectionName = name),
                Arg.Any<MongoCollectionSettings>()
            )
            .Returns(collection);
        MongoDbSessionOptions options = new()
        {
            CollectionPrefix = "tenant-a_",
            TenantIdAccessor = new Testing.StaticTenantIdAccessor("tenant-a"),
            UserIdAccessor = new Testing.StaticUserIdAccessor("user-1"),
            TimeProvider = new Testing.FixedTestTimeProvider(new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero))
        };
        using MongoDbSession session = new(new MongoClient("mongodb://localhost:27017"), database, options);
        TenantDocument document = new() { Id = ObjectId.GenerateNewId(), Name = "item" };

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
        IAsyncCursor<TenantDocument> cursor = Substitute.For<IAsyncCursor<TenantDocument>>();
        int moveNextCalls = 0;
        cursor.MoveNextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(Interlocked.Increment(ref moveNextCalls) == 1));
        cursor.Current.Returns([new TenantDocument { Id = ObjectId.GenerateNewId() }]);

        IMongoCollection<TenantDocument> collection = Substitute.For<IMongoCollection<TenantDocument>>();
        collection.FindAsync(
                Arg.Do<FilterDefinition<TenantDocument>>(filter => queryFilter = filter),
                Arg.Any<FindOptions<TenantDocument, TenantDocument>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult(cursor));
        collection.ReplaceOneAsync(
                Arg.Do<FilterDefinition<TenantDocument>>(filter => updateFilter = filter),
                Arg.Any<TenantDocument>(),
                Arg.Any<ReplaceOptions>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult<ReplaceOneResult>(new ReplaceOneResult.Acknowledged(1, 1, null)));

        IMongoDatabase database = Substitute.For<IMongoDatabase>();
        database.GetCollection<TenantDocument>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>())
            .Returns(collection);
        MongoDbSessionOptions options = new()
        {
            CollectionPrefix = "tenant-a_",
            TenantIdAccessor = new Testing.StaticTenantIdAccessor("tenant-a"),
            UserIdAccessor = new Testing.StaticUserIdAccessor("user-1"),
            TimeProvider = new Testing.FixedTestTimeProvider(new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero))
        };
        using MongoDbSession session = new(new MongoClient("mongodb://localhost:27017"), database, options);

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
        IMongoDatabase database = Substitute.For<IMongoDatabase>();
        using MongoDbSession session = new(
            new MongoClient("mongodb://localhost:27017"),
            database,
            new MongoDbSessionOptions { TenantIdAccessor = new Testing.StaticTenantIdAccessor(null) }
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
        IMongoDbSession session = Substitute.For<IMongoDbSession>();
        session.QueryAsync<EventDocument>(
                Arg.Any<string>(),
                Arg.Any<Expression<Func<EventDocument, bool>>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromResult<IList<EventDocument>>(existing.ToList()));
        session.CreateAsync(
                Arg.Any<string>(),
                Arg.Do<EventDocument>(document => created.Add(document)),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.CompletedTask);
        MongoDbEventStore store = new(session, new Testing.StaticTenantIdAccessor("tenant-a"));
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
                [new StoredEvent { EventType = "Conflict", Payload = "conflict", OccurredAt = occurredAt }]
            )
        );
    }

    [Fact]
    public async Task GivenMongoOutboxStore_WhenAddingAndMarkingFailed_ThenShouldPersistAndUpdate()
    {
        // Arrange
        List<OutboxDocument> documents = [];
        List<OutboxDocument> updated = [];
        IMongoDbSession session = Substitute.For<IMongoDbSession>();
        session.CreateAsync(
                Arg.Any<string>(),
                Arg.Do<OutboxDocument>(document => documents.Add(document)),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.CompletedTask);
        session.QueryOrderedAsync<OutboxDocument>(
                Arg.Any<string>(),
                Arg.Any<Expression<Func<OutboxDocument, bool>>>(),
                Arg.Any<Expression<Func<OutboxDocument, object>>>(),
                Arg.Any<bool>(),
                Arg.Any<int?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromResult<IList<OutboxDocument>>(documents.ToList()));
        session.QueryAsync<OutboxDocument>(
                Arg.Any<string>(),
                Arg.Any<Expression<Func<OutboxDocument, bool>>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromResult<IList<OutboxDocument>>(documents.ToList()));
        session.UpdateAsync(
                Arg.Any<string>(),
                Arg.Do<OutboxDocument>(document => updated.Add(document)),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.CompletedTask);
        MongoDbOutboxStore store = new(
            session,
            new Testing.StaticTenantIdAccessor("tenant-a"),
            new Testing.StaticUserIdAccessor("user-1"),
            new Testing.StaticCorrelationIdAccessor("correlation-1")
        );
        OutboxMessage message = new()
        {
            Type = "test",
            Payload = "payload",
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
        pending[0].TenantId.ShouldBe("tenant-a");
        pending[0].UserId.ShouldBe("user-1");
        pending[0].CorrelationId.ShouldBe("correlation-1");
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
        IMongoDbSession session = Substitute.For<IMongoDbSession>();
        session.QueryAsync<InboxDocument>(
                Arg.Any<string>(),
                Arg.Any<Expression<Func<InboxDocument, bool>>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromResult<IList<InboxDocument>>(documents.ToList()));
        session.CreateAsync(
                Arg.Any<string>(),
                Arg.Do<InboxDocument>(document => documents.Add(document)),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.CompletedTask);
        MongoDbInboxStore store = new(session);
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
    public async Task GivenMongoOutboxStore_WhenGettingPending_ThenShouldOrderAndLimitInDatabase()
    {
        // Arrange
        Expression<Func<OutboxDocument, object>>? capturedOrderBy = null;
        bool capturedDescending = true;
        int? capturedLimit = null;
        IMongoDbSession session = Substitute.For<IMongoDbSession>();
        OutboxDocument document = new()
        {
            Id = ObjectId.GenerateNewId(),
            MessageId = Guid.NewGuid(),
            Type = "test",
            Payload = "payload",
            OccurredAt = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc)
        };
        session.QueryOrderedAsync<OutboxDocument>(
                "carcass_outbox",
                Arg.Any<Expression<Func<OutboxDocument, bool>>>(),
                Arg.Do<Expression<Func<OutboxDocument, object>>>(orderBy => capturedOrderBy = orderBy),
                Arg.Do<bool>(descending => capturedDescending = descending),
                Arg.Do<int?>(limit => capturedLimit = limit),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult<IList<OutboxDocument>>([document]));
        MongoDbOutboxStore store = new(session);

        // Act
        IReadOnlyList<OutboxMessage> pending = await store.GetPendingAsync(5, document.OccurredAt);

        // Assert
        pending.ShouldHaveSingleItem().Id.ShouldBe(document.MessageId);
        capturedLimit.ShouldBe(5);
        capturedDescending.ShouldBeFalse();
        capturedOrderBy.ShouldNotBeNull();
        capturedOrderBy.ToString().ShouldContain("OccurredAt");
    }

    [Fact]
    public async Task GivenMongoOutboxStore_WhenClaiming_ThenShouldLeaseOnceAndAllowExpiredReclaim()
    {
        // Arrange
        InMemoryMongoSession session = new();
        MongoDbOutboxStore store = new(session);
        DateTime occurredAt = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);
        await store.AddAsync(new OutboxMessage { Type = "test", Payload = "payload", OccurredAt = occurredAt });

        // Act
        IReadOnlyList<OutboxMessage> first = await store.ClaimPendingAsync(
            10,
            occurredAt,
            "worker-a",
            TimeSpan.FromMinutes(1),
            5
        );
        IReadOnlyList<OutboxMessage> concurrent = await store.ClaimPendingAsync(
            10,
            occurredAt,
            "worker-b",
            TimeSpan.FromMinutes(1),
            5
        );
        IReadOnlyList<OutboxMessage> reclaimed = await store.ClaimPendingAsync(
            10,
            occurredAt.AddMinutes(2),
            "worker-b",
            TimeSpan.FromMinutes(1),
            5
        );

        // Assert
        first.ShouldHaveSingleItem().LockOwner.ShouldBe("worker-a");
        concurrent.ShouldBeEmpty();
        reclaimed.ShouldHaveSingleItem().LockOwner.ShouldBe("worker-b");
    }

    [Fact]
    public async Task GivenMongoInboxStore_WhenPreviousClaimExpires_ThenShouldReclaimUnprocessedMessage()
    {
        // Arrange
        InMemoryMongoSession session = new();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero));
        MongoDbInboxStore store = new(session, timeProvider, TimeSpan.FromMinutes(1));
        (await store.TryBeginProcessingAsync("message-crash", "tenant-a")).ShouldBeTrue();
        (await store.TryBeginProcessingAsync("message-crash", "tenant-a")).ShouldBeFalse();

        // Act
        timeProvider.UtcNow = timeProvider.UtcNow.AddMinutes(2);
        MongoDbInboxStore restarted = new(session, timeProvider, TimeSpan.FromMinutes(1));
        bool reclaimed = await restarted.TryBeginProcessingAsync("message-crash", "tenant-a");
        await restarted.MarkProcessedAsync("message-crash");
        bool duplicate = await restarted.TryBeginProcessingAsync("message-crash", "tenant-a");

        // Assert
        reclaimed.ShouldBeTrue();
        duplicate.ShouldBeFalse();
    }

    [Fact]
    public async Task GivenMongoInboxStore_WhenWriteFails_ThenShouldPropagate()
    {
        // Arrange
        IMongoDbSession session = Substitute.For<IMongoDbSession>();
        session.QueryAsync<InboxDocument>(
                Arg.Any<string>(),
                Arg.Any<Expression<Func<InboxDocument, bool>>>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult<IList<InboxDocument>>([]));
        session.CreateAsync(
                Arg.Any<string>(),
                Arg.Any<InboxDocument>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromException(new InvalidOperationException("write failed")));
        MongoDbInboxStore store = new(session);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() =>
            store.TryBeginProcessingAsync("message-write", "tenant-a")
        );
    }

    public sealed class TenantDocument : IIdentifiableDocument, ITenantifiableDocument, IMongoDbAuditableDocument,
        ISoftDeletableDocument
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