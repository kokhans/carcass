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

using Carcass.Core;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Data.Core.Audit;
using Carcass.Data.Core.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

// ReSharper disable SwitchStatementMissingSomeEnumCasesNoDefault
// ReSharper disable SwitchStatementHandlesSomeKnownEnumValuesWithDefault

namespace Carcass.Data.EntityFrameworkCore.Extensions;

/// <summary>
///     Provides extension methods for the <see cref="EntityEntry" /> type,
///     allowing the addition of auditing functionalities.
/// </summary>
public static class EntityEntryExtensions
{
    /// <summary>
    ///     Converts an <see cref="EntityEntry" /> into an <see cref="AuditEntry" /> using the specified dependencies.
    /// </summary>
    /// <param name="entityEntry">
    ///     The <see cref="EntityEntry" /> being converted, which contains the entity and its change
    ///     state.
    /// </param>
    /// <param name="timeProvider">The time provider used to timestamp the audit entry.</param>
    /// <param name="correlationIdAccessor">The accessor used to attach the current correlation identifier.</param>
    /// <returns>
    ///     An <see cref="AuditEntry" /> containing audit information or null if the entity's state is not Added, Modified, or
    ///     Deleted.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="entityEntry" />, <paramref name="timeProvider" />, or
    ///     <paramref name="correlationIdAccessor" /> is null.
    /// </exception>
    public static AuditEntry? ToAuditEntry(
        this EntityEntry entityEntry,
        TimeProvider timeProvider,
        ICorrelationIdAccessor correlationIdAccessor
    ) => entityEntry.ToAuditEntry(timeProvider, correlationIdAccessor, null, null, null);

    /// <summary>
    ///     Converts an <see cref="EntityEntry" /> into an <see cref="AuditEntry" /> using explicit context metadata.
    /// </summary>
    /// <param name="entityEntry">The entity entry to convert.</param>
    /// <param name="timeProvider">The time provider used to timestamp the audit entry.</param>
    /// <param name="correlationIdAccessor">The correlation identifier accessor.</param>
    /// <param name="userId">The current user identifier.</param>
    /// <param name="tenantId">The current tenant identifier.</param>
    /// <param name="redactor">The optional audit value redactor.</param>
    /// <returns>The audit entry, or null when the entity state is not audited.</returns>
    public static AuditEntry? ToAuditEntry(
        this EntityEntry entityEntry,
        TimeProvider timeProvider,
        ICorrelationIdAccessor correlationIdAccessor,
        string? userId,
        string? tenantId,
        AuditValueRedactor? redactor
    )
    {
        ArgumentVerifier.NotNull(entityEntry, nameof(entityEntry));
        ArgumentVerifier.NotNull(timeProvider, nameof(timeProvider));
        ArgumentVerifier.NotNull(correlationIdAccessor, nameof(correlationIdAccessor));

        string? correlationIdValue = correlationIdAccessor.TryGetCorrelationId();
        AuditEntry auditEntry = new()
        {
            EntityName = entityEntry.Metadata.GetTableName() ?? entityEntry.Metadata.ClrType.Name,
            Timestamp = timeProvider.GetUtcNow().UtcDateTime,
            TenantId = tenantId,
            UserId = userId,
            CorrelationId = correlationIdValue
        };

        bool isSoftDeleted = entityEntry.State == EntityState.Modified
                             && entityEntry.Entity is ISoftDeletable<Guid> {IsDeleted: true};

        switch (entityEntry.State)
        {
            case EntityState.Added:
                auditEntry.OperationType = OperationType.Created;
                break;
            case EntityState.Modified:
                auditEntry.OperationType = isSoftDeleted ? OperationType.Deleted : OperationType.Updated;
                break;
            case EntityState.Deleted:
                auditEntry.OperationType = OperationType.Deleted;
                break;

            default:
                return null;
        }

        bool hasCompositeKey = entityEntry.Properties.Count(p => p.Metadata.IsPrimaryKey()) > 1;
        List<string> primaryKeyParts = [];

        foreach (PropertyEntry propertyEntry in entityEntry.Properties)
        {
            object? currentValue = propertyEntry.CurrentValue;
            object? originalValue = propertyEntry.OriginalValue;

            if (propertyEntry.Metadata.IsPrimaryKey())
            {
                primaryKeyParts.Add(
                    hasCompositeKey
                        ? $"{propertyEntry.Metadata.Name}={currentValue}"
                        : currentValue?.ToString() ?? string.Empty
                );
                continue;
            }

            string propertyName = propertyEntry.Metadata.Name;

            switch (entityEntry.State)
            {
                case EntityState.Added:
                    auditEntry.NewValues[propertyName] = redactor?.Redact(propertyName, currentValue) ?? currentValue;
                    break;
                case EntityState.Modified:
                    if (propertyEntry.IsModified && !Equals(originalValue, currentValue))
                    {
                        auditEntry.OldValues[propertyName] = redactor?.Redact(propertyName, originalValue) ?? originalValue;
                        auditEntry.NewValues[propertyName] = redactor?.Redact(propertyName, currentValue) ?? currentValue;
                    }

                    break;
                case EntityState.Deleted:
                    auditEntry.OldValues[propertyName] = redactor?.Redact(propertyName, originalValue) ?? originalValue;
                    break;
            }
        }

        if (primaryKeyParts.Count > 0)
            auditEntry.PrimaryKey = string.Join(",", primaryKeyParts);

        Guid? transactionId = entityEntry.Context.Database.CurrentTransaction?.TransactionId;
        if (!string.IsNullOrWhiteSpace(transactionId?.ToString()))
            auditEntry.Metadata["TransactionId"] = transactionId;

        if (!string.IsNullOrWhiteSpace(correlationIdValue))
            auditEntry.Metadata["CorrelationId"] = correlationIdValue;
        if (!string.IsNullOrWhiteSpace(userId))
            auditEntry.Metadata["UserId"] = userId;
        if (!string.IsNullOrWhiteSpace(tenantId))
            auditEntry.Metadata["TenantId"] = tenantId;

        return auditEntry;
    }
}