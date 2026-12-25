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
using Carcass.Core.Abstracts;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Audit;
using Carcass.Data.Core.Entities.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Tenancy;
using Carcass.Data.Core.UnitsOfWork.Abstracts;
using Carcass.Data.EntityFrameworkCore.Audit;
using Carcass.Data.EntityFrameworkCore.Checkpoints;
using Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;
using Carcass.Data.EntityFrameworkCore.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.EventStores;
using Carcass.Data.EntityFrameworkCore.Extensions;
using Carcass.Data.EntityFrameworkCore.Inbox;
using Carcass.Data.EntityFrameworkCore.Outbox;
using Carcass.Data.EntityFrameworkCore.Snapshotting;
using Carcass.Data.EntityFrameworkCore.Tenancy;
using Carcass.Data.EntityFrameworkCore.UnitsOfWork;
using Carcass.Multitenancy.Core.Accessors;
using Carcass.Multitenancy.Core.Extensions;
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Data;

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
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
        using TenantTestDbContext tenantA = CreateTenantContext(connection, "tenant-a");
        tenantA.Database.EnsureCreated();
        TenantItem first = new() {Id = Guid.NewGuid(), Name = "first", Password = "secret"};
        tenantA.Items.Add(first);
        tenantA.SaveChanges();

        // Act & Assert
        first.TenantId.ShouldBe("tenant-a");

        using (TenantTestDbContext tenantB = CreateTenantContext(connection, "tenant-b"))
        {
            tenantB.Items.AsNoTracking().ToList().ShouldBeEmpty();
            tenantB.Items.Add(new TenantItem {Id = Guid.NewGuid(), Name = "second"});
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
    public void GivenAuditedTenantContext_WhenSavingSensitiveEntity_ThenShouldSetMetadataAndRedact()
    {
        // Arrange
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
        Testing.FixedTestTimeProvider timeProvider = new(new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero));
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a", timeProvider, useAudit: true);
        context.Database.EnsureCreated();

        // Act
        context.Items.Add(new TenantItem {Id = Guid.NewGuid(), Name = "name", Password = "super-secret"});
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
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        TenantItem item = new() {Id = Guid.NewGuid(), Name = "delete-me"};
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
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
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
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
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
            [new StoredEvent {EventType = "EventThree", Payload = "three", OccurredAt = occurredAt}]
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
                [new StoredEvent {EventType = "Conflict", Payload = "conflict", OccurredAt = occurredAt}]
            )
        );
    }

    [Fact]
    public async Task GivenUnitOfWork_WhenCommittingAndRollingBack_ThenShouldManageTransactions()
    {
        // Arrange
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        using EntityFrameworkCoreUnitOfWork<TenantTestDbContext> unitOfWork = new(context);

        // Act
        await unitOfWork.BeginTransactionAsync(IsolationLevel.Serializable);
        unitOfWork.HasActiveTransaction.ShouldBeTrue();
        unitOfWork.TransactionId.ShouldNotBeNull();
        await Should.ThrowAsync<InvalidOperationException>(() => unitOfWork.BeginTransactionAsync());
        context.Items.Add(new TenantItem {Id = Guid.NewGuid(), Name = "committed"});
        (await unitOfWork.SaveChangesAsync()).ShouldBeGreaterThan(0);
        await unitOfWork.CommitTransactionAsync();

        // Assert
        unitOfWork.HasActiveTransaction.ShouldBeFalse();
        unitOfWork.TransactionId.ShouldBeNull();
        context.ChangeTracker.Clear();
        context.Items.Count().ShouldBe(1);

        await unitOfWork.BeginTransactionAsync();
        context.Items.Add(new TenantItem {Id = Guid.NewGuid(), Name = "rolled-back"});
        await unitOfWork.SaveChangesAsync();
        await unitOfWork.RollbackTransactionAsync();
        context.ChangeTracker.Clear();
        context.Items.Count().ShouldBe(1);
    }

    [Fact]
    public async Task GivenOutboxStore_WhenProcessingMessages_ThenShouldScheduleAndCompleteRetries()
    {
        // Arrange
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
        using TenantTestDbContext context = CreateTenantContext(connection, "tenant-a");
        context.Database.EnsureCreated();
        EntityFrameworkCoreOutboxStore<TenantTestDbContext> store = new(context);
        DateTime occurredAt = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        OutboxMessage message = new()
        {
            Type = "test",
            Payload = "payload",
            OccurredAt = occurredAt,
            TenantId = "tenant-a"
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
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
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
        using SqliteConnection connection = Testing.TestData.CreateSqliteConnection();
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