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

using System.Data;
using System.Text.Json;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Audit;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.Entities.Abstracts;
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.EventSourcing.Snapshotting;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Tenancy;
using Carcass.Data.EntityFrameworkCore.Audit;
using Carcass.Data.EntityFrameworkCore.Checkpoints;
using Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;
using Carcass.Data.EntityFrameworkCore.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.EventStores;
using Carcass.Data.EntityFrameworkCore.Extensions;
using Carcass.Data.EntityFrameworkCore.HealthChecks;
using Carcass.Data.EntityFrameworkCore.Inbox;
using Carcass.Data.EntityFrameworkCore.Outbox;
using Carcass.Data.EntityFrameworkCore.Sessions;
using Carcass.Data.EntityFrameworkCore.Snapshotting;
using Carcass.Data.EntityFrameworkCore.Tenancy;
using Carcass.Multitenancy.Core.Accessors;
using Carcass.Multitenancy.Core.Extensions;
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Data.EntityFrameworkCore.UnitTests;

public sealed class EntityFrameworkCoreTenantAndDataTests
{
    [Fact]
    public void GivenInvalidTenantDataOptions_WhenValidated_ThenShouldThrowWithClearErrors()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(() => TenantDataOptions.Create("tenant-a", TenantIsolationMode.SharedDatabase, ""));
        Should.Throw<ArgumentException>(() =>
            TenantDataOptions.Create("tenant-a", TenantIsolationMode.DatabasePerTenant, "DataSource=:memory:")
        );
        Should.Throw<ArgumentException>(() =>
            TenantDataOptions.Create("tenant-a", TenantIsolationMode.SchemaPerTenant, "DataSource=:memory:")
        );
        Should.Throw<ArgumentException>(() =>
            TenantDataOptions.Create(
                "tenant-a",
                TenantIsolationMode.SharedDatabase,
                "DataSource=:memory:",
                collectionPrefix: " "
            )
        );
    }

    [Fact]
    public async Task GivenAmbientScopes_WhenTenantDataOptionsResolveCurrent_ThenShouldIsolateConcurrentTenants()
    {
        // Arrange
        TenantAccessor<Testing.TestTenant> accessor = new();
        TenantDataOptionsProvider provider = new(
            tenantId => TenantDataOptions.Create(
                tenantId,
                TenantIsolationMode.SharedDatabase,
                $"Data Source={tenantId}.db",
                collectionPrefix: $"{tenantId}_"
            ),
            accessor
        );

        // Act & Assert
        await Task.WhenAll(
            accessor.RunAsync(
                new Testing.TestTenant("tenant-a"),
                async () =>
                {
                    await Task.Yield();
                    provider.GetCurrent().CollectionPrefix.ShouldBe("tenant-a_");
                    provider.GetCurrent().TenantId.ShouldBe("tenant-a");
                }
            ),
            accessor.RunAsync(
                new Testing.TestTenant("tenant-b"),
                async () =>
                {
                    await Task.Yield();
                    provider.GetCurrent().CollectionPrefix.ShouldBe("tenant-b_");
                    provider.GetCurrent().TenantId.ShouldBe("tenant-b");
                }
            )
        );
        Should.Throw<InvalidOperationException>(() => provider.GetCurrent());
    }

    [Fact]
    public void GivenTenantContexts_WhenQueryingAndUpdating_ThenShouldAssignTenantAndBlockCrossTenantWrites()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext tenantA = CreateTenantContext(connection, "tenant-a");
        tenantA.Database.EnsureCreated();
        TenantItem first = new() { Id = Guid.NewGuid(), Name = "first", Password = "secret" };
        tenantA.Items.Add(first);
        tenantA.SaveChanges();

        // Act & Assert
        first.TenantId.ShouldBe("tenant-a");

        using (TenantTestDbContext tenantB = CreateTenantContext(connection, "tenant-b"))
        {
            tenantB.Items.AsNoTracking().ToList().ShouldBeEmpty();
            tenantB.Items.Add(new TenantItem { Id = Guid.NewGuid(), Name = "second" });
            tenantB.SaveChanges();
        }

        using (TenantTestDbContext tenantARead = CreateTenantContext(connection, "tenant-a"))
            tenantARead.Items.AsNoTracking().Select(item => item.Name).ShouldBe(["first"]);

        using (TenantTestDbContext tenantBAttempt = CreateTenantContext(connection, "tenant-b"))
        {
            TenantItem entity = tenantBAttempt.Items.Single();
            entity.TenantId = "tenant-a";
            Should.Throw<InvalidOperationException>(() => tenantBAttempt.SaveChanges());
        }
    }

    [Fact]
    public void GivenTenantContext_WhenUpdatingDetachedEntity_ThenShouldBlockCrossTenantAndAllowOwnTenant()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext tenantA = CreateTenantContext(connection, "tenant-a");
        tenantA.Database.EnsureCreated();
        TenantItem item = new() { Id = Guid.NewGuid(), Name = "original" };
        tenantA.Items.Add(item);
        tenantA.SaveChanges();
        Guid itemId = item.Id;

        // Act & Assert
        using (TenantTestDbContext tenantB = CreateTenantContext(connection, "tenant-b"))
        {
            TenantItem detached = new()
            {
                Id = itemId,
                Name = "hijacked",
                TenantId = "tenant-a"
            };
            tenantB.Items.Update(detached);
            Should.Throw<InvalidOperationException>(() => tenantB.SaveChanges());
        }

        using (TenantTestDbContext tenantAUpdate = CreateTenantContext(connection, "tenant-a"))
        {
            TenantItem detached = new()
            {
                Id = itemId,
                Name = "updated",
                TenantId = "tenant-a"
            };
            tenantAUpdate.Items.Update(detached);
            tenantAUpdate.SaveChanges();
        }

        using (TenantTestDbContext verify = CreateTenantContext(connection, "tenant-a"))
        {
            TenantItem loaded = verify.Items.AsNoTracking().Single(entity => entity.Id == itemId);
            loaded.Name.ShouldBe("updated");
        }
    }

    [Fact]
    public void GivenAuditedTenantContext_WhenSavingSensitiveEntity_ThenShouldSetMetadataAndRedact()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero));
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a", timeProvider, useAudit: true);
        context.Database.EnsureCreated();

        // Act
        context.Items.Add(new TenantItem { Id = Guid.NewGuid(), Name = "name", Password = "super-secret" });
        context.SaveChanges();

        // Assert
        AuditEntry entry = context.Set<AuditEntry>().AsNoTracking().Single();
        entry.TenantId.ShouldBe("tenant-a");
        entry.UserId.ShouldBe("user-1");
        entry.CorrelationId.ShouldBe("correlation-1");
        GetStringValue(entry.Metadata["TenantId"]).ShouldBe("tenant-a");
        GetStringValue(entry.Metadata["CorrelationId"]).ShouldBe("correlation-1");
        GetStringValue(entry.NewValues["Password"]).ShouldBe("[REDACTED]");
        GetStringValue(entry.NewValues["Name"]).ShouldBe("name");
    }

    [Fact]
    public void GivenTenantContext_WhenSoftDeleting_ThenShouldHideDeletedItem()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        TenantItem item = new() { Id = Guid.NewGuid(), Name = "delete-me" };
        context.Items.Add(item);
        context.SaveChanges();

        // Act
        context.Items.Remove(item);
        context.SaveChanges();
        context.ChangeTracker.Clear();

        // Assert
        item.IsDeleted.ShouldBeTrue();
        context.Items.AsNoTracking().ToList().ShouldBeEmpty();
    }

    [Fact]
    public void GivenTenantFactory_WhenCreatingContexts_ThenShouldApplyTenantOptions()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        TenantDataOptionsProvider optionsProvider = new(tenantId => TenantDataOptions.Create(
            tenantId,
            tenantId == "tenant-schema" ? TenantIsolationMode.SchemaPerTenant : TenantIsolationMode.DatabasePerTenant,
            "DataSource=:memory:",
            databaseName: $"db_{tenantId}",
            schemaName: tenantId == "tenant-schema" ? "tenant_a" : null
        ));
        EntityFrameworkCoreTenantDbContextFactory<TenantTestDbContext> factory = new(
            optionsProvider,
            options =>
            {
                DbContextOptionsBuilder<TenantTestDbContext> builder =
                    new DbContextOptionsBuilder<TenantTestDbContext>().UseSqlite(connection);
                builder.UseCarcassTenantDataOptions(options);
                return builder.Options;
            },
            options => new TenantTestDbContext(
                options,
                TimeProvider.System,
                new Testing.StaticUserIdAccessor("user-1"),
                new SystemTextJsonProvider(new JsonSerializerOptions()),
                new Testing.StaticCorrelationIdAccessor("correlation-1"),
                null,
                new Testing.StaticTenantIdAccessor(options.FindTenantDataOptionsExtension()?.Options.TenantId ?? string.Empty)
            )
        );

        // Act
        using TenantTestDbContext databaseTenant = factory.CreateDbContext("tenant-db");
        using TenantTestDbContext schemaTenant = factory.CreateDbContext("tenant-schema");

        // Assert
        databaseTenant.TenantDataOptions!.TenantId.ShouldBe("tenant-db");
        databaseTenant.TenantDataOptions.IsolationMode.ShouldBe(TenantIsolationMode.DatabasePerTenant);
        databaseTenant.TenantDataOptions.DatabaseName.ShouldBe("db_tenant-db");
        schemaTenant.TenantDataOptions!.SchemaName.ShouldBe("tenant_a");
        schemaTenant.Model.GetDefaultSchema().ShouldBe("tenant_a");
    }

    [Fact]
    public async Task GivenEventStore_WhenAppendingAndLoading_ThenShouldEnforceOptimisticConcurrency()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        EntityFrameworkCoreEventStore<TenantTestDbContext> eventStore = new(context);
        Guid aggregateId = Guid.NewGuid();
        DateTime occurredAt = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);

        // Act
        long firstVersion = await eventStore.AppendEventsAsync(
            "Order",
            aggregateId,
            -1,
            [
                new StoredEvent {EventType = "EventOne", Payload = "one", OccurredAt = occurredAt},
                new StoredEvent {EventType = "EventTwo", Payload = "two", OccurredAt = occurredAt}
            ]
        );
        IReadOnlyList<StoredEvent> loaded = await eventStore.LoadEventsAsync("Order", aggregateId, 1);
        long secondVersion = await eventStore.AppendEventsAsync(
            "Order",
            aggregateId,
            1,
            [new StoredEvent { EventType = "EventThree", Payload = "three", OccurredAt = occurredAt }]
        );

        // Assert
        firstVersion.ShouldBe(1);
        secondVersion.ShouldBe(2);
        loaded.Count.ShouldBe(1);
        loaded[0].Version.ShouldBe(1);
        loaded[0].EventType.ShouldBe("EventTwo");
        await Should.ThrowAsync<EventStreamConcurrencyException>(() =>
            eventStore.AppendEventsAsync(
                "Order",
                aggregateId,
                0,
                [new StoredEvent { EventType = "Conflict", Payload = "conflict", OccurredAt = occurredAt }]
            )
        );
    }

    [Fact]
    public async Task GivenEventStore_WhenLoading_ThenShouldRoundTripMetadataAndExposeConflictDetails()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        EntityFrameworkCoreEventStore<TenantTestDbContext> eventStore = new(
            context,
            new Testing.StaticTenantIdAccessor("tenant-a")
        );
        Guid aggregateId = Guid.NewGuid();
        Guid eventId = Guid.NewGuid();
        DateTime occurredAt = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        await eventStore.AppendEventsAsync(
            "Order",
            aggregateId,
            -1,
            [
                new StoredEvent
                {
                    EventId = eventId,
                    EventType = "orders.event",
                    Payload = "payload",
                    OccurredAt = occurredAt,
                    UserId = "user-1",
                    CorrelationId = "correlation-1"
                }
            ]
        );

        // Act
        IReadOnlyList<StoredEvent> loaded = await eventStore.LoadEventsAsync("Order", aggregateId);
        EventStreamConcurrencyException conflict = await Should.ThrowAsync<EventStreamConcurrencyException>(() =>
            eventStore.AppendEventsAsync(
                "Order",
                aggregateId,
                -1,
                [new StoredEvent { EventType = "orders.conflict", Payload = "conflict", OccurredAt = occurredAt }]
            )
        );

        // Assert
        StoredEvent storedEvent = loaded.ShouldHaveSingleItem();
        storedEvent.EventId.ShouldBe(eventId);
        storedEvent.AggregateType.ShouldBe("Order");
        storedEvent.AggregateId.ShouldBe(aggregateId);
        storedEvent.Version.ShouldBe(0);
        storedEvent.EventType.ShouldBe("orders.event");
        storedEvent.OccurredAt.ShouldBe(occurredAt);
        storedEvent.TenantId.ShouldBe("tenant-a");
        storedEvent.UserId.ShouldBe("user-1");
        storedEvent.CorrelationId.ShouldBe("correlation-1");
        conflict.AggregateType.ShouldBe("Order");
        conflict.AggregateId.ShouldBe(aggregateId);
        conflict.ExpectedVersion.ShouldBe(-1);
        conflict.ActualVersion.ShouldBe(0);
    }

    [Fact]
    public async Task GivenEventStore_WhenAccessingAcrossTenants_ThenShouldFilterStreamsAndRejectForeignEvents()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext contextA = CreateTenantContext(connection, "tenant-a");
        contextA.Database.EnsureCreated();
        EntityFrameworkCoreEventStore<TenantTestDbContext> storeA = new(
            contextA,
            new Testing.StaticTenantIdAccessor("tenant-a")
        );
        Guid aggregateId = Guid.NewGuid();
        DateTime occurredAt = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        await storeA.AppendEventsAsync(
            "Order",
            aggregateId,
            -1,
            [new StoredEvent { EventType = "orders.event", Payload = "payload", OccurredAt = occurredAt }]
        );

        using TenantTestDbContext contextB = CreateTenantContext(connection, "tenant-b");
        EntityFrameworkCoreEventStore<TenantTestDbContext> storeB = new(contextB);

        // Act
        IReadOnlyList<StoredEvent> loaded = await storeB.LoadEventsAsync("Order", aggregateId);
        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            storeB.AppendEventsAsync(
                "Order",
                Guid.NewGuid(),
                -1,
                [
                    new StoredEvent
                    {
                        TenantId = "tenant-a",
                        EventType = "orders.event",
                        Payload = "payload",
                        OccurredAt = occurredAt
                    }
                ]
            )
        );

        // Assert
        loaded.ShouldBeEmpty();
        exception.Message.ShouldContain("tenant-a");
    }

    [Fact]
    public async Task GivenEventStoreAndOutboxStore_WhenTransactionCommitsOrRollsBack_ThenShouldPersistAtomically()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        using EntityFrameworkCoreSession<TenantTestDbContext> session = new(context);
        EntityFrameworkCoreEventStore<TenantTestDbContext> eventStore = new(context);
        EntityFrameworkCoreOutboxStore<TenantTestDbContext> outboxStore = new(context);
        Guid aggregateId = Guid.NewGuid();
        DateTime occurredAt = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        OutboxMessage message = new()
        {
            Type = "orders.notification",
            Payload = "payload",
            OccurredAt = occurredAt,
            TenantId = "tenant-a"
        };

        // Act
        await session.BeginTransactionAsync();
        await eventStore.AppendEventsAsync(
            "Order",
            aggregateId,
            -1,
            [new StoredEvent { EventType = "orders.event", Payload = "payload", OccurredAt = occurredAt }]
        );
        await outboxStore.AddAsync(message);
        await session.CommitTransactionAsync();
        context.ChangeTracker.Clear();

        // Assert
        (await eventStore.LoadEventsAsync("Order", aggregateId)).Count.ShouldBe(1);
        (await outboxStore.GetPendingAsync(10, occurredAt)).Count.ShouldBe(1);

        await session.BeginTransactionAsync();
        await eventStore.AppendEventsAsync(
            "Order",
            aggregateId,
            0,
            [new StoredEvent { EventType = "orders.event", Payload = "second", OccurredAt = occurredAt }]
        );
        await outboxStore.AddAsync(
            new OutboxMessage { Type = "orders.notification", Payload = "second", OccurredAt = occurredAt }
        );
        await session.RollbackTransactionAsync();
        context.ChangeTracker.Clear();
        (await eventStore.LoadEventsAsync("Order", aggregateId)).Count.ShouldBe(1);
        (await outboxStore.GetPendingAsync(10, occurredAt)).Count.ShouldBe(1);

        await session.BeginTransactionAsync();
        await outboxStore.AddAsync(
            new OutboxMessage { Type = "orders.notification", Payload = "third", OccurredAt = occurredAt }
        );
        await Should.ThrowAsync<EventStreamConcurrencyException>(() =>
            eventStore.AppendEventsAsync(
                "Order",
                aggregateId,
                -1,
                [new StoredEvent { EventType = "orders.event", Payload = "conflict", OccurredAt = occurredAt }]
            )
        );
        await session.RollbackTransactionAsync();
        context.ChangeTracker.Clear();
        (await eventStore.LoadEventsAsync("Order", aggregateId)).Count.ShouldBe(1);
        (await outboxStore.GetPendingAsync(10, occurredAt)).Count.ShouldBe(1);
    }

    [Fact]
    public async Task GivenEventSourcedRepository_WhenSnapshotPolicyIsExplicit_ThenShouldReplaySnapshotAndTail()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero));
        EntityFrameworkCoreEventStore<TenantTestDbContext> eventStore = new(context);
        EntityFrameworkCoreSnapshotRepository<TenantTestDbContext> snapshots = new(
            context,
            new Testing.StaticTenantIdAccessor("tenant-a"),
            timeProvider
        );
        DomainEventTypeRegistry registry = new();
        registry.Register<EfTestEvent>("tests.ef-event");
        EventSourcedAggregateRepository repository = new(
            eventStore,
            new SystemTextJsonProvider(new JsonSerializerOptions()),
            registry,
            snapshotRepository: snapshots,
            options: new EventSourcingOptions { SnapshotPolicy = SnapshotPolicy.Explicit },
            timeProvider: timeProvider
        );
        EfTestAggregate aggregate = new() { Id = Guid.NewGuid() };
        aggregate.Apply(new EfTestEvent("first"));

        // Act
        await repository.SaveAggregateAsync(aggregate);
        await repository.SaveSnapshotAsync(aggregate);
        aggregate.Apply(new EfTestEvent("second"));
        await repository.SaveAggregateAsync(aggregate);
        context.ChangeTracker.Clear();
        EfTestAggregate loaded = await repository.LoadAggregateAsync<EfTestAggregate>(aggregate.Id);

        // Assert
        loaded.Value.ShouldBe("second");
        loaded.Version.ShouldBe(1);
        context.Set<SnapshotRecord>().AsNoTracking().Count().ShouldBe(1);
    }

    [Fact]
    public async Task GivenEntityFrameworkCoreStorage_WhenHealthChecked_ThenShouldReportReachable()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        EntityFrameworkCoreStorageHealthCheck<TenantTestDbContext> healthCheck = new(context);

        // Act
        HealthCheckResult result = await healthCheck.CheckHealthAsync(new HealthCheckContext());

        // Assert
        result.Status.ShouldBe(HealthStatus.Healthy);
    }

    [Fact]
    public void GivenCarcassDataModel_WhenInspectingEventEntity_ThenShouldUseStreamKeyAndEventIndexes()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");

        // Act
        var eventEntity = context.Model.FindEntityType(typeof(EventRecord))!;
        string[] keyProperties = eventEntity.FindPrimaryKey()!.Properties.Select(property => property.Name).ToArray();
        var eventIdIndex = eventEntity.GetIndexes().Single(index => index.Properties.Count == 1 &&
                                                                     index.Properties[0].Name == nameof(EventRecord.EventId));

        // Assert
        keyProperties.ShouldBe([nameof(EventRecord.AggregateType), nameof(EventRecord.AggregateId), nameof(EventRecord.Version)]);
        eventIdIndex.IsUnique.ShouldBeTrue();
    }

    [Fact]
    public async Task GivenSession_WhenCommittingAndRollingBack_ThenShouldManageTransactions()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        using EntityFrameworkCoreSession<TenantTestDbContext> session = new(context);

        // Act
        await session.BeginTransactionAsync(IsolationLevel.Serializable);
        session.HasActiveTransaction.ShouldBeTrue();
        session.TransactionId.ShouldNotBeNull();
        await Should.ThrowAsync<InvalidOperationException>(() => session.BeginTransactionAsync());
        context.Items.Add(new TenantItem { Id = Guid.NewGuid(), Name = "committed" });
        await session.SaveChangesAsync();
        await session.CommitTransactionAsync();

        // Assert
        session.HasActiveTransaction.ShouldBeFalse();
        session.TransactionId.ShouldBeNull();
        context.ChangeTracker.Clear();
        context.Items.Count().ShouldBe(1);

        await session.BeginTransactionAsync();
        context.Items.Add(new TenantItem { Id = Guid.NewGuid(), Name = "rolled-back" });
        await session.SaveChangesAsync();
        await session.RollbackTransactionAsync();
        context.ChangeTracker.Clear();
        context.Items.Count().ShouldBe(1);
    }

    [Fact]
    public async Task GivenOutboxStore_WhenNonDuplicateWriteFails_ThenShouldPropagate()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER fail_outbox_insert BEFORE INSERT ON carcass_outbox " +
            "WHEN NEW.Payload = 'boom' BEGIN SELECT RAISE(ABORT, 'forced'); END;"
        );
        EntityFrameworkCoreOutboxStore<TenantTestDbContext> store = new(context);
        OutboxMessage message = new()
        {
            Type = "test",
            Payload = "boom",
            OccurredAt = new DateTime(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc)
        };

        // Act & Assert
        await Should.ThrowAsync<DbUpdateException>(() => store.AddAsync(message));
        (await store.GetPendingAsync(10, message.OccurredAt)).ShouldBeEmpty();
    }

    [Fact]
    public async Task GivenOutboxStore_WhenClaiming_ThenShouldLeaseOnceAndAllowExpiredReclaim()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext contextA = CreateTenantContext(connection, "tenant-a");
        contextA.Database.EnsureCreated();
        EntityFrameworkCoreOutboxStore<TenantTestDbContext> storeA = new(contextA);
        DateTime occurredAt = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        await storeA.AddAsync(new OutboxMessage { Type = "test", Payload = "payload", OccurredAt = occurredAt });
        contextA.ChangeTracker.Clear();

        // Act
        IReadOnlyList<OutboxMessage> first = await storeA.ClaimPendingAsync(
            10,
            occurredAt,
            "worker-a",
            TimeSpan.FromMinutes(1),
            5
        );
        using TenantTestDbContext contextB = CreateTenantContext(connection, "tenant-a");
        EntityFrameworkCoreOutboxStore<TenantTestDbContext> storeB = new(contextB);
        IReadOnlyList<OutboxMessage> concurrent = await storeB.ClaimPendingAsync(
            10,
            occurredAt,
            "worker-b",
            TimeSpan.FromMinutes(1),
            5
        );
        IReadOnlyList<OutboxMessage> reclaimed = await storeB.ClaimPendingAsync(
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
    public async Task GivenOutboxStore_WhenClaimAndCompleteUseSameContext_ThenShouldClearLeaseFields()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        EntityFrameworkCoreOutboxStore<TenantTestDbContext> store = new(context);
        DateTime occurredAt = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        OutboxMessage message = new() { Type = "test", Payload = "payload", OccurredAt = occurredAt };
        await store.AddAsync(message);

        // Act
        IReadOnlyList<OutboxMessage> claimed = await store.ClaimPendingAsync(
            10,
            occurredAt,
            "worker-a",
            TimeSpan.FromMinutes(1),
            5
        );
        await store.MarkProcessedAsync(message.Id, occurredAt.AddMinutes(1));
        context.ChangeTracker.Clear();
        OutboxRecord record = context.Set<OutboxRecord>().AsNoTracking().Single();

        // Assert
        claimed.ShouldHaveSingleItem().LockOwner.ShouldBe("worker-a");
        record.ProcessedAt.ShouldBe(occurredAt.AddMinutes(1));
        record.LockedUntil.ShouldBeNull();
        record.LockOwner.ShouldBeNull();
    }

    [Fact]
    public async Task GivenOutboxProcessor_WhenAttemptsAreExhausted_ThenShouldDeadLetterMessage()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        EntityFrameworkCoreOutboxStore<TenantTestDbContext> store = new(context);
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero));
        await store.AddAsync(new OutboxMessage
        {
            Type = "test",
            Payload = "fail",
            OccurredAt = timeProvider.UtcNow.UtcDateTime
        });
        context.ChangeTracker.Clear();
        OutboxProcessor processor = new(
            store,
            timeProvider,
            new OutboxProcessingOptions { MaxAttempts = 1, LockDuration = TimeSpan.FromMinutes(1) }
        );

        // Act
        int processed = await processor.ProcessBatchAsync(
            10,
            (_, _) => throw new InvalidOperationException("boom")
        );
        context.ChangeTracker.Clear();
        OutboxRecord record = context.Set<OutboxRecord>().AsNoTracking().Single();

        // Assert
        processed.ShouldBe(0);
        record.Attempts.ShouldBe(1);
        record.DeadLetteredAt.ShouldNotBeNull();
        record.ProcessedAt.ShouldBeNull();
        record.LockedUntil.ShouldBeNull();
        record.LockOwner.ShouldBeNull();
        (await store.GetPendingAsync(10, timeProvider.UtcNow.UtcDateTime)).ShouldBeEmpty();
    }

    [Fact]
    public async Task GivenInboxStore_WhenNonDuplicateWriteFails_ThenShouldPropagate()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER fail_inbox_insert BEFORE INSERT ON carcass_inbox " +
            "WHEN NEW.MessageId = 'fail-write' BEGIN SELECT RAISE(ABORT, 'forced'); END;"
        );
        EntityFrameworkCoreInboxStore<TenantTestDbContext> store = new(context);

        // Act & Assert
        await Should.ThrowAsync<DbUpdateException>(() =>
            store.TryBeginProcessingAsync("fail-write", "tenant-a")
        );
    }

    [Fact]
    public async Task GivenInboxStore_WhenPreviousClaimExpires_ThenShouldReclaimUnprocessedMessage()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext contextA = CreateTenantContext(connection, "tenant-a");
        contextA.Database.EnsureCreated();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero));
        EntityFrameworkCoreInboxStore<TenantTestDbContext> storeA = new(
            contextA,
            timeProvider,
            TimeSpan.FromMinutes(1)
        );
        (await storeA.TryBeginProcessingAsync("message-crash", "tenant-a")).ShouldBeTrue();
        (await storeA.TryBeginProcessingAsync("message-crash", "tenant-a")).ShouldBeFalse();
        contextA.ChangeTracker.Clear();

        // Act
        timeProvider.UtcNow = timeProvider.UtcNow.AddMinutes(2);
        using TenantTestDbContext contextB = CreateTenantContext(connection, "tenant-a", timeProvider);
        EntityFrameworkCoreInboxStore<TenantTestDbContext> storeB = new(
            contextB,
            timeProvider,
            TimeSpan.FromMinutes(1)
        );
        bool reclaimed = await storeB.TryBeginProcessingAsync("message-crash", "tenant-a");
        await storeB.MarkProcessedAsync("message-crash");
        bool duplicate = await storeB.TryBeginProcessingAsync("message-crash", "tenant-a");

        // Assert
        reclaimed.ShouldBeTrue();
        duplicate.ShouldBeFalse();
    }

    [Fact]
    public async Task GivenOutboxStore_WhenProcessingMessages_ThenShouldScheduleAndCompleteRetries()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        EntityFrameworkCoreOutboxStore<TenantTestDbContext> store = new(
            context,
            new Testing.StaticTenantIdAccessor("tenant-a"),
            new Testing.StaticUserIdAccessor("user-1"),
            new Testing.StaticCorrelationIdAccessor("correlation-1")
        );
        DateTime occurredAt = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        OutboxMessage message = new()
        {
            Type = "test",
            Payload = "payload",
            OccurredAt = occurredAt
        };
        await store.AddAsync(message);
        await store.AddAsync(message);

        // Act
        IReadOnlyList<OutboxMessage> pending = await store.GetPendingAsync(10, occurredAt);
        await store.MarkFailedAsync(message.Id, "failed", occurredAt.AddMinutes(5));
        IReadOnlyList<OutboxMessage> beforeRetry = await store.GetPendingAsync(10, occurredAt.AddMinutes(1));
        IReadOnlyList<OutboxMessage> readyForRetry = await store.GetPendingAsync(10, occurredAt.AddMinutes(6));
        await store.MarkProcessedAsync(message.Id, occurredAt.AddMinutes(7));
        IReadOnlyList<OutboxMessage> completed = await store.GetPendingAsync(10, occurredAt.AddHours(1));

        // Assert
        pending.Count.ShouldBe(1);
        pending[0].TenantId.ShouldBe("tenant-a");
        pending[0].UserId.ShouldBe("user-1");
        pending[0].CorrelationId.ShouldBe("correlation-1");
        beforeRetry.ShouldBeEmpty();
        readyForRetry.Count.ShouldBe(1);
        readyForRetry[0].Attempts.ShouldBe(1);
        readyForRetry[0].LastError.ShouldBe("failed");
        completed.ShouldBeEmpty();
    }

    [Fact]
    public async Task GivenInboxStore_WhenHandlingDuplicatesAndFailures_ThenShouldBeIdempotent()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        EntityFrameworkCoreInboxStore<TenantTestDbContext> store = new(context);

        // Act & Assert
        (await store.TryBeginProcessingAsync("message-1", "tenant-a")).ShouldBeTrue();
        (await store.TryBeginProcessingAsync("message-1", "tenant-a")).ShouldBeFalse();
        await store.MarkProcessedAsync("message-1");
        (await store.TryBeginProcessingAsync("message-1", "tenant-a")).ShouldBeFalse();

        (await store.TryBeginProcessingAsync("message-2", "tenant-a")).ShouldBeTrue();
        await store.MarkFailedAsync("message-2");
        (await store.TryBeginProcessingAsync("message-2", "tenant-a")).ShouldBeTrue();
    }

    [Fact]
    public async Task GivenSnapshotAndCheckpointStores_WhenSavingAndLoading_ThenShouldPersistValues()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero));
        EntityFrameworkCoreSnapshotRepository<TenantTestDbContext> snapshots = new(
            context,
            new Testing.StaticTenantIdAccessor("tenant-a"),
            timeProvider
        );
        EntityFrameworkCoreCheckpointRepository<TenantTestDbContext> checkpoints = new(
            context,
            new Testing.StaticTenantIdAccessor("tenant-a")
        );

        // Act
        await snapshots.SaveSnapshotAsync("Aggregate:1", 1, "payload", 3);
        await checkpoints.SaveCheckpointAsync("stream", "group", 5);
        var snapshot = await snapshots.LoadSnapshotAsync("Aggregate:1");
        var checkpoint = await checkpoints.LoadCheckpointAsync("stream", "group");

        // Assert
        snapshot.ShouldNotBeNull();
        snapshot.Payload.ShouldBe("payload");
        snapshot.AggregateSchemaVersion.ShouldBe(1);
        checkpoint.ShouldNotBeNull();
        checkpoint.CommittedPosition.ShouldBe(5);
    }

    private static SqliteConnection CreateConnection()
    {
        SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        return connection;
    }

    private sealed class EfTestAggregate : Aggregate
    {
        public string? Value { get; set; }

        protected override void When(IDomainEvent @event)
        {
            if (@event is EfTestEvent testEvent)
                Value = testEvent.Value;
        }
    }

    private sealed record EfTestEvent(string Value) : IDomainEvent;

    private static string tenantIdFromContext(TenantTestDbContext context) => context.CurrentTenantId ?? string.Empty;

    private static TenantTestDbContext CreateTenantContext(
        SqliteConnection connection,
        string tenantId,
        TimeProvider? timeProvider = null,
        bool useAudit = false
    )
    {
        TenantDataOptions tenantDataOptions = TenantDataOptions.Create(
            tenantId,
            TenantIsolationMode.SharedDatabase,
            "DataSource=:memory:"
        );
        DbContextOptionsBuilder<TenantTestDbContext> builder =
            new DbContextOptionsBuilder<TenantTestDbContext>().UseSqlite(connection);
        builder.UseCarcassTenantDataOptions(tenantDataOptions);
        if (useAudit)
            builder.UseCarcassAudit(useAuditEntry: true, JsonColumnType.Jsonb);
        return new TenantTestDbContext(
            builder.Options,
            timeProvider ?? TimeProvider.System,
            new Testing.StaticUserIdAccessor("user-1"),
            new SystemTextJsonProvider(new JsonSerializerOptions()),
            new Testing.StaticCorrelationIdAccessor("correlation-1"),
            tenantDataOptions,
            new Testing.StaticTenantIdAccessor(tenantId)
        );
    }

    private static string? GetStringValue(object? value) =>
        value is JsonElement element
            ? element.ValueKind == JsonValueKind.Null ? null : element.GetString()
            : value?.ToString();

    private sealed class TenantTestDbContext(
        DbContextOptions<TenantTestDbContext> options,
        TimeProvider timeProvider,
        IUserIdAccessor userIdAccessor,
        ISerializationProvider serializationProvider,
        ICorrelationIdAccessor correlationIdAccessor,
        TenantDataOptions? tenantDataOptions = null,
        ITenantIdAccessor? tenantIdAccessor = null
    ) : EntityFrameworkCoreDbContext<TenantTestDbContext>(
        options,
        timeProvider,
        userIdAccessor,
        serializationProvider,
        correlationIdAccessor,
        tenantDataOptions,
        tenantIdAccessor
    )
    {
        public DbSet<TenantItem> Items => Set<TenantItem>();
    }

    private sealed class TenantItem : ITenantifiableEntity, IAuditableEntity, ISoftDeletableEntity
    {
        public Guid Id { get; set; }
        public string? TenantId { get; set; }
        public string? Name { get; set; }
        public string? Password { get; set; }
        public bool IsDeleted { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}