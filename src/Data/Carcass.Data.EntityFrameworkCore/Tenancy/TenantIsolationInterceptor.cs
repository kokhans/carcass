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
using Carcass.Data.Core.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.Entities.Abstracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Carcass.Data.EntityFrameworkCore.Tenancy;

/// <summary>
///     Assigns and protects tenant identifiers on tracked entities.
/// </summary>
public sealed class TenantIsolationInterceptor(Func<string?> currentTenantIdProvider) : SaveChangesInterceptor
{
    private readonly Func<string?> _currentTenantIdProvider =
        currentTenantIdProvider ?? throw new ArgumentNullException(nameof(currentTenantIdProvider));

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        ArgumentVerifier.NotNull(eventData);
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentVerifier.NotNull(eventData);
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
            return;

        string? currentTenantId = _currentTenantIdProvider();
        foreach (var entityEntry in context.ChangeTracker.Entries<ITenantifiableEntity>())
        {
            var tenantIdProperty = entityEntry.Property(nameof(ITenantifiable<Guid>.TenantId));
            string? currentValue = entityEntry.Entity.TenantId;

            switch (entityEntry.State)
            {
                case EntityState.Added:
                    if (!string.IsNullOrWhiteSpace(currentTenantId))
                    {
                        if (string.IsNullOrWhiteSpace(currentValue))
                            entityEntry.Entity.TenantId = currentTenantId;
                        else if (!string.Equals(currentValue, currentTenantId, StringComparison.Ordinal))
                            throw new InvalidOperationException(
                                $"Cannot add entity for tenant '{currentValue}' while tenant '{currentTenantId}' is active."
                            );
                    }

                    break;
                case EntityState.Modified:
                    string? originalValue = tenantIdProperty.OriginalValue as string;
                    if (!string.Equals(originalValue, currentValue, StringComparison.Ordinal))
                        throw new InvalidOperationException("Tenant identifier cannot be changed.");
                    if (!string.IsNullOrWhiteSpace(currentTenantId) &&
                        (!string.Equals(originalValue, currentTenantId, StringComparison.Ordinal) ||
                         !string.Equals(currentValue, currentTenantId, StringComparison.Ordinal)))
                        throw new InvalidOperationException(
                            $"Cannot update entity for tenant '{currentValue}' while tenant '{currentTenantId}' is active."
                        );
                    break;
                case EntityState.Deleted:
                    string? deletedTenantId = tenantIdProperty.OriginalValue as string;
                    if (!string.IsNullOrWhiteSpace(currentTenantId) &&
                        !string.Equals(deletedTenantId, currentTenantId, StringComparison.Ordinal))
                        throw new InvalidOperationException(
                            $"Cannot delete entity for tenant '{deletedTenantId}' while tenant '{currentTenantId}' is active."
                        );
                    break;
            }
        }
    }
}