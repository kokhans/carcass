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

using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Data.Core.Audit;
using Carcass.Data.EntityFrameworkCore.Audit;
using Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;
using Carcass.Data.EntityFrameworkCore.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.Extensions;
using Carcass.Data.EntityFrameworkCore.Sessions;
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Json.Providers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Carcass.Data.EntityFrameworkCore.UnitTests;

public sealed class EntityFrameworkCoreIntegrationTests
{
    [Fact]
    public void GivenAddedEntity_WhenSavingChangesSynchronously_ThenShouldSetAuditFieldsAndCreateAuditEntry()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        FixedTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        using TestDbContext context = CreateContext(connection, timeProvider);
        context.Database.EnsureCreated();
        TestEntity entity = new()
        {
            Id = Guid.NewGuid(),
            Name = "first"
        };

        // Act
        context.TestEntities.Add(entity);
        context.SaveChanges();

        // Assert
        entity.CreatedBy.ShouldBe("user-1");
        entity.CreatedAt.ShouldBe(timeProvider.UtcNow.UtcDateTime);
        entity.IsDeleted.ShouldBeFalse();

        AuditEntry auditEntry = context.Set<AuditEntry>().AsNoTracking().Single();
        auditEntry.OperationType.ShouldBe(OperationType.Created);
        auditEntry.PrimaryKey.ShouldBe(entity.Id.ToString("D", CultureInfo.InvariantCulture));
        GetStringValue(auditEntry.NewValues["Name"]).ShouldBe("first");
        GetStringValue(auditEntry.Metadata["CorrelationId"]).ShouldBe("correlation-1");
    }

    [Fact]
    public void GivenModifiedEntity_WhenSavingChangesSynchronously_ThenShouldRecordUpdatedValues()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        FixedTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        using TestDbContext context = CreateContext(connection, timeProvider);
        context.Database.EnsureCreated();
        TestEntity entity = new()
        {
            Id = Guid.NewGuid(),
            Name = "before"
        };
        context.TestEntities.Add(entity);
        context.SaveChanges();

        // Act
        timeProvider.UtcNow = new DateTimeOffset(2026, 1, 2, 4, 0, 0, TimeSpan.Zero);
        entity.Name = "after";
        context.SaveChanges();

        // Assert
        entity.UpdatedBy.ShouldBe("user-1");
        entity.UpdatedAt.ShouldBe(timeProvider.UtcNow.UtcDateTime);
        AuditEntry updatedEntry = context.Set<AuditEntry>()
            .AsNoTracking()
            .Single(auditEntry => auditEntry.OperationType == OperationType.Updated);
        GetStringValue(updatedEntry.OldValues["Name"]).ShouldBe("before");
        GetStringValue(updatedEntry.NewValues["Name"]).ShouldBe("after");
    }

    [Fact]
    public void GivenSoftDeletableEntity_WhenRemoved_ThenShouldSoftDeleteAndExcludeFromQueries()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        FixedTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        using TestDbContext context = CreateContext(connection, timeProvider);
        context.Database.EnsureCreated();
        TestEntity entity = new()
        {
            Id = Guid.NewGuid(),
            Name = "soft-delete"
        };
        context.TestEntities.Add(entity);
        context.SaveChanges();

        // Act
        timeProvider.UtcNow = new DateTimeOffset(2026, 1, 2, 5, 0, 0, TimeSpan.Zero);
        context.TestEntities.Remove(entity);
        context.SaveChanges();

        // Assert
        entity.IsDeleted.ShouldBeTrue();
        entity.UpdatedBy.ShouldBe("user-1");
        entity.UpdatedAt.ShouldBe(timeProvider.UtcNow.UtcDateTime);

        AuditEntry deletedEntry = context.Set<AuditEntry>()
            .AsNoTracking()
            .Single(auditEntry => auditEntry.OperationType == OperationType.Deleted);
        GetBoolValue(deletedEntry.NewValues["IsDeleted"]).ShouldBeTrue();

        context.ChangeTracker.Clear();
        context.TestEntities.AsNoTracking().ToList().ShouldBeEmpty();
    }

    [Fact]
    public void GivenHardDeletedAuditableEntity_WhenRemoved_ThenShouldRecordOldValues()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        FixedTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        using TestDbContext context = CreateContext(connection, timeProvider);
        context.Database.EnsureCreated();
        HardDeleteEntity entity = new()
        {
            Id = Guid.NewGuid(),
            Name = "to-delete"
        };
        context.HardDeleteEntities.Add(entity);
        context.SaveChanges();

        // Act
        context.HardDeleteEntities.Remove(entity);
        context.SaveChanges();

        // Assert
        AuditEntry deletedEntry = context.Set<AuditEntry>()
            .AsNoTracking()
            .Single(auditEntry => auditEntry.OperationType == OperationType.Deleted);
        GetStringValue(deletedEntry.OldValues["Name"]).ShouldBe("to-delete");
    }

    [Fact]
    public void GivenCompositeKeyEntity_WhenDeleted_ThenShouldSerializeCompositePrimaryKey()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        FixedTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        using TestDbContext context = CreateContext(connection, timeProvider);
        context.Database.EnsureCreated();
        CompositeEntity entity = new()
        {
            Id = Guid.NewGuid(),
            Code = "ABC",
            Name = "composite"
        };
        context.CompositeEntities.Add(entity);
        context.SaveChanges();

        // Act
        context.CompositeEntities.Remove(entity);
        context.SaveChanges();

        // Assert
        AuditEntry deletedEntry = context.Set<AuditEntry>()
            .AsNoTracking()
            .Single(auditEntry => auditEntry.OperationType == OperationType.Deleted);
        deletedEntry.PrimaryKey.ShouldNotBeNull();
        deletedEntry.PrimaryKey.ShouldContain("Code=ABC");
        deletedEntry.PrimaryKey.ShouldContain("Id=");
    }

    [Fact]
    public async Task GivenSession_WhenTransactionsEndOrSessionDisposed_ThenShouldMaintainStateCorrectly()
    {
        // Arrange
        using SqliteConnection connection = CreateConnection();
        FixedTimeProvider timeProvider = new(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        using TestDbContext context = CreateContext(connection, timeProvider);
        context.Database.EnsureCreated();
        EntityFrameworkCoreSession<TestDbContext> session = new(context);
        using (session)
        {
            // Act & Assert
            await session.BeginTransactionAsync();
            session.TransactionId.ShouldNotBeNull();
            await Should.ThrowAsync<InvalidOperationException>(() => session.BeginTransactionAsync());
            await session.RollbackTransactionAsync();
            session.TransactionId.ShouldBeNull();
            context.Database.CurrentTransaction.ShouldBeNull();

            await session.BeginTransactionAsync();
            await session.CommitTransactionAsync();
            session.TransactionId.ShouldBeNull();
        }

        await Should.ThrowAsync<ObjectDisposedException>(() => session.SaveChangesAsync());
    }

    private static string? GetStringValue(object? value) =>
        value is JsonElement element
            ? element.ValueKind == JsonValueKind.Null ? null : element.GetString()
            : value?.ToString();

    private static bool GetBoolValue(object? value) =>
        value is JsonElement element ? element.GetBoolean() : value is bool boolean && boolean;

    private static SqliteConnection CreateConnection()
    {
        SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();

        return connection;
    }

    private static TestDbContext CreateContext(
        SqliteConnection connection,
        FixedTimeProvider timeProvider
    )
    {
        DbContextOptionsBuilder<TestDbContext> optionsBuilder = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection);
        optionsBuilder.UseCarcassAudit(useAuditEntry: true, JsonColumnType.Jsonb);
        DbContextOptions<TestDbContext> options = optionsBuilder.Options;

        return new TestDbContext(
            options,
            timeProvider,
            new StaticUserIdAccessor(),
            new SystemTextJsonProvider(new JsonSerializerOptions()),
            new StaticCorrelationIdAccessor()
        );
    }

    private sealed class TestDbContext(
        DbContextOptions<TestDbContext> options,
        TimeProvider timeProvider,
        IUserIdAccessor userIdAccessor,
        ISerializationProvider serializationProvider,
        ICorrelationIdAccessor correlationIdAccessor
    ) : EntityFrameworkCoreDbContext<TestDbContext>(
        options,
        timeProvider,
        userIdAccessor,
        serializationProvider,
        correlationIdAccessor
    )
    {
        public DbSet<TestEntity> TestEntities => Set<TestEntity>();
        public DbSet<HardDeleteEntity> HardDeleteEntities => Set<HardDeleteEntity>();
        public DbSet<CompositeEntity> CompositeEntities => Set<CompositeEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<TestEntity>(entity =>
            {
                entity.Property(item => item.Name).HasMaxLength(256);
                entity.Property(item => item.CreatedBy).HasMaxLength(256);
                entity.Property(item => item.UpdatedBy).HasMaxLength(256);
            });
            modelBuilder.Entity<HardDeleteEntity>(entity =>
            {
                entity.Property(item => item.Name).HasMaxLength(256);
                entity.Property(item => item.CreatedBy).HasMaxLength(256);
                entity.Property(item => item.UpdatedBy).HasMaxLength(256);
            });
            modelBuilder.Entity<CompositeEntity>().HasKey(entity => new { entity.Id, entity.Code });
        }
    }

    private sealed class TestEntity : IAuditableEntity, ISoftDeletableEntity
    {
        public Guid Id { get; set; }
        [MaxLength(256)]
        public string? Name { get; set; }
        public bool IsDeleted { get; set; }
        [MaxLength(256)]
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        [MaxLength(256)]
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    private sealed class HardDeleteEntity : IAuditableEntity
    {
        public Guid Id { get; set; }
        [MaxLength(256)]
        public string? Name { get; set; }
        [MaxLength(256)]
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        [MaxLength(256)]
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    private sealed class CompositeEntity : IIdentifiableEntity
    {
        public Guid Id { get; set; }
        [MaxLength(64)]
        public string Code { get; set; } = string.Empty;
        [MaxLength(256)]
        public string? Name { get; set; }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class StaticUserIdAccessor : IUserIdAccessor
    {
        public string TryGetUserId() => "user-1";
    }

    private sealed class StaticCorrelationIdAccessor : ICorrelationIdAccessor
    {
        public string TryGetCorrelationId() => "correlation-1";
    }
}