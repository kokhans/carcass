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
using System.Reflection;
using Carcass.Core;
using Carcass.Core.Extensions;
using Carcass.Data.Core.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.Checkpoints;
using Carcass.Data.EntityFrameworkCore.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.EventStores;
using Carcass.Data.EntityFrameworkCore.Inbox;
using Carcass.Data.EntityFrameworkCore.Outbox;
using Carcass.Data.EntityFrameworkCore.Snapshotting;
using Carcass.Data.EntityFrameworkCore.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

// ReSharper disable UnusedMethodReturnValue.Global
// ReSharper disable UnusedMember.Global

namespace Carcass.Data.EntityFrameworkCore.Extensions;

/// <summary>
///     Provides extension methods for <see cref="ModelBuilder" /> to assist with advanced model configuration in Entity
///     Framework Core.
/// </summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    ///     Applies a snake_case naming convention to all tables, columns, keys, foreign keys, and indexes
    ///     within the specified <see cref="ModelBuilder" /> instance.
    /// </summary>
    /// <param name="modelBuilder">The <see cref="ModelBuilder" /> instance to apply the snake_case convention to.</param>
    /// <returns>The <see cref="ModelBuilder" /> instance after applying the snake_case naming convention.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="modelBuilder" /> is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown if an entity type is not mapped to a table, resulting in a null or empty table name.
    /// </exception>
    public static ModelBuilder ApplySnakeCaseNamingConvention(this ModelBuilder modelBuilder)
    {
        ArgumentVerifier.NotNull(modelBuilder);

        foreach (IMutableEntityType mutableEntityType in modelBuilder.Model.GetEntityTypes())
        {
            string? rawTableName = mutableEntityType.GetTableName();
            if (string.IsNullOrWhiteSpace(rawTableName))
                throw new InvalidOperationException(
                    $"Entity type {mutableEntityType.Name} is not mapped to the table.");

            string tableName = rawTableName.ToSnakeCase()!;
            string? schema = mutableEntityType.GetSchema();
            mutableEntityType.SetTableName(tableName);

            foreach (IMutableProperty mutableProperty in mutableEntityType.GetProperties())
            {
                string? columnName = mutableProperty.GetColumnName(StoreObjectIdentifier.Table(tableName, schema));
                if (!string.IsNullOrWhiteSpace(columnName))
                    mutableProperty.SetColumnName(columnName.ToSnakeCase()!);
            }

            foreach (IMutableKey mutableKey in mutableEntityType.GetKeys())
            {
                string? keyName = mutableKey.GetName();
                if (!string.IsNullOrWhiteSpace(keyName))
                    mutableKey.SetName(keyName.ToSnakeCase()!);
            }

            foreach (IMutableForeignKey mutableForeignKey in mutableEntityType.GetForeignKeys())
            {
                string? constraintName = mutableForeignKey.GetConstraintName();
                if (!string.IsNullOrWhiteSpace(constraintName))
                    mutableForeignKey.SetConstraintName(constraintName.ToSnakeCase()!);
            }

            foreach (IMutableIndex mutableIndex in mutableEntityType.GetIndexes())
            {
                string? databaseName = mutableIndex.GetDatabaseName();
                if (!string.IsNullOrWhiteSpace(databaseName))
                    mutableIndex.SetDatabaseName(databaseName.ToSnakeCase()!);
            }
        }

        return modelBuilder;
    }

    /// <summary>
    ///     Removes the "AspNet" prefix from table names in the model's entity types.
    /// </summary>
    /// <param name="modelBuilder">The <see cref="ModelBuilder" /> used to configure the entity types.</param>
    /// <returns>The updated <see cref="ModelBuilder" /> instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="modelBuilder" /> is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown if any entity type does not have a valid table name assigned.
    /// </exception>
    public static ModelBuilder DeleteAspNetPrefix(this ModelBuilder modelBuilder)
    {
        ArgumentVerifier.NotNull(modelBuilder);

        const string tableNamePrefix = "AspNet";

        IList<IMutableEntityType> mutableEntityTypes = modelBuilder.Model.GetEntityTypes().ToList();
        foreach (IMutableEntityType mutableEntityType in mutableEntityTypes)
        {
            string? tableName = mutableEntityType.GetTableName();
            if (string.IsNullOrWhiteSpace(tableName))
                throw new InvalidOperationException(
                    $"Entity type {mutableEntityType.Name} is not mapped to the table.");

            string newTableName = tableName.StartsWith(tableNamePrefix, StringComparison.Ordinal)
                ? tableName[tableNamePrefix.Length..]
                : tableName;
            if (!string.IsNullOrWhiteSpace(newTableName))
                mutableEntityType.SetTableName(newTableName);
        }

        return modelBuilder;
    }

    /// <summary>
    ///     Applies a query filter to all entities implementing the ISoftDeletableEntity interface,
    ///     ensuring that only entities with IsDeleted set to false are included in query results.
    /// </summary>
    /// <param name="modelBuilder">
    ///     The <see cref="ModelBuilder" /> used to apply the query filter to the entity types.
    /// </param>
    /// <returns>The modified <see cref="ModelBuilder" /> for further configuration.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="modelBuilder" /> is null.</exception>
    public static ModelBuilder ApplyIsDeletedQueryFilter(this ModelBuilder modelBuilder)
    {
        ArgumentVerifier.NotNull(modelBuilder);

        foreach (IMutableEntityType mutableEntityType in modelBuilder.Model.GetEntityTypes())
        {
            IMutableProperty? mutableProperty = mutableEntityType.FindProperty(nameof(ISoftDeletableEntity.IsDeleted));
            if (mutableProperty is null ||
                mutableProperty.ClrType != typeof(bool) ||
                mutableProperty.PropertyInfo is null) continue;
            ParameterExpression parameterExpression = Expression.Parameter(
                mutableEntityType.ClrType,
                mutableEntityType.Name.ToLowerInvariant()
            );
            LambdaExpression lambdaExpression = Expression.Lambda(
                Expression.Equal(
                    Expression.Property(parameterExpression, mutableProperty.PropertyInfo),
                    Expression.Constant(false)), parameterExpression
            );
            mutableEntityType.SetQueryFilter(lambdaExpression);
        }

        return modelBuilder;
    }

    /// <summary>
    ///     Applies entity type configurations from the specified assembly to the <see cref="ModelBuilder" /> instance.
    /// </summary>
    /// <param name="modelBuilder">
    ///     The <see cref="ModelBuilder" /> instance used to apply the configurations.
    /// </param>
    /// <param name="assembly">
    ///     The assembly to scan for <see cref="IEntityTypeConfiguration{TEntity}" /> implementations.
    /// </param>
    /// <returns>The updated <see cref="ModelBuilder" /> instance with the configurations applied.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown if <paramref name="modelBuilder" /> or <paramref name="assembly" /> is null.
    /// </exception>
    public static ModelBuilder ApplyEntityConfigurations(this ModelBuilder modelBuilder, Assembly assembly)
    {
        ArgumentVerifier.NotNull(modelBuilder);
        ArgumentVerifier.NotNull(assembly);

        return modelBuilder.ApplyConfigurationsFromAssembly(assembly);
    }

    /// <summary>
    ///     Applies a tenant query filter to all entity types with a tenant identifier.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <param name="tenantDbContext">The tenant context providing the current tenant identifier.</param>
    /// <returns>The same model builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    public static ModelBuilder ApplyTenantQueryFilter(
        this ModelBuilder modelBuilder,
        ITenantDbContext tenantDbContext
    )
    {
        ArgumentVerifier.NotNull(modelBuilder);
        ArgumentVerifier.NotNull(tenantDbContext);

        PropertyInfo currentTenantProperty = typeof(ITenantDbContext).GetProperty(nameof(ITenantDbContext.CurrentTenantId))!;
        foreach (IMutableEntityType mutableEntityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ITenantifiableEntity).IsAssignableFrom(mutableEntityType.ClrType))
                continue;

            IMutableProperty? tenantProperty = mutableEntityType.FindProperty(nameof(ITenantifiableEntity.TenantId));
            if (tenantProperty?.PropertyInfo is null)
                continue;

            ParameterExpression parameter = Expression.Parameter(mutableEntityType.ClrType, "entity");
            BinaryExpression tenantEqual = Expression.Equal(
                Expression.Property(parameter, tenantProperty.PropertyInfo),
                Expression.Property(Expression.Constant(tenantDbContext), currentTenantProperty)
            );
            IMutableProperty? softDeleteProperty = mutableEntityType.FindProperty(nameof(ISoftDeletableEntity.IsDeleted));
            Expression filterBody = tenantEqual;
            if (softDeleteProperty?.PropertyInfo is not null && softDeleteProperty.ClrType == typeof(bool))
            {
                filterBody = Expression.AndAlso(
                    Expression.Equal(
                        Expression.Property(parameter, softDeleteProperty.PropertyInfo),
                        Expression.Constant(false)
                    ),
                    tenantEqual
                );
            }

            mutableEntityType.SetQueryFilter(Expression.Lambda(filterBody, parameter));
        }

        return modelBuilder;
    }

    /// <summary>
    ///     Configures provider support entities for events, snapshots, checkpoints, outbox, and inbox.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <returns>The same model builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="modelBuilder" /> is null.</exception>
    public static ModelBuilder ApplyCarcassDataModel(this ModelBuilder modelBuilder)
    {
        ArgumentVerifier.NotNull(modelBuilder);

        modelBuilder.Entity<EventRecord>(builder =>
        {
            builder.ToTable("carcass_events");
            builder.HasKey(record => new { record.AggregateType, record.AggregateId, record.Version });
            builder.Property(record => record.AggregateType).HasMaxLength(256).IsRequired();
            builder.Property(record => record.EventType).HasMaxLength(1024).IsRequired();
            builder.Property(record => record.Payload).IsRequired();
            builder.Property(record => record.TenantId).HasMaxLength(128);
            builder.Property(record => record.UserId).HasMaxLength(128);
            builder.Property(record => record.CorrelationId).HasMaxLength(128);
            builder.HasIndex(record => record.EventId).IsUnique();
        });

        modelBuilder.Entity<SnapshotRecord>(builder =>
        {
            builder.ToTable("carcass_snapshots");
            builder.HasKey(record => record.AggregateKey);
            builder.Property(record => record.AggregateKey).HasMaxLength(512).IsRequired();
            builder.Property(record => record.TenantId).HasMaxLength(128);
        });

        modelBuilder.Entity<CheckpointRecord>(builder =>
        {
            builder.ToTable("carcass_checkpoints");
            builder.HasKey(record => new { record.GroupName, record.StreamName });
            builder.Property(record => record.GroupName).HasMaxLength(256).IsRequired();
            builder.Property(record => record.StreamName).HasMaxLength(256).IsRequired();
            builder.Property(record => record.TenantId).HasMaxLength(128);
        });

        modelBuilder.Entity<OutboxRecord>(builder =>
        {
            builder.ToTable("carcass_outbox");
            builder.HasKey(record => record.Id);
            builder.Property(record => record.Type).HasMaxLength(1024).IsRequired();
            builder.Property(record => record.Payload).IsRequired();
            builder.Property(record => record.TenantId).HasMaxLength(128);
            builder.Property(record => record.UserId).HasMaxLength(128);
            builder.Property(record => record.CorrelationId).HasMaxLength(128);
            builder.Property(record => record.IdempotencyKey).HasMaxLength(256);
            builder.Property(record => record.LockOwner).HasMaxLength(128);
            builder.HasIndex(record => record.IdempotencyKey).IsUnique();
            builder.HasIndex(record => new { record.ProcessedAt, record.DeadLetteredAt, record.NextAttemptAt });
            builder.HasIndex(record => record.LockedUntil);
        });

        modelBuilder.Entity<InboxRecord>(builder =>
        {
            builder.ToTable("carcass_inbox");
            builder.HasKey(record => record.MessageId);
            builder.Property(record => record.MessageId).HasMaxLength(256).IsRequired();
            builder.Property(record => record.TenantId).HasMaxLength(128);
            builder.HasIndex(record => record.LockedUntil);
        });

        return modelBuilder;
    }

}