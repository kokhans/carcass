// MIT License
//
// Copyright (c) 2022-2025 Serhii Kokhan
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

using Carcass.Data.Core.Sessions.Abstracts;
using Carcass.Data.EntityFrameworkCore.Entities.Abstracts;

// ReSharper disable UnusedMemberInSuper.Global
// ReSharper disable UnusedMember.Global

namespace Carcass.Data.EntityFrameworkCore.Sessions.Abstracts;

/// <summary>
///     Defines a session contract for Entity Framework Core operations and transaction management.
/// </summary>
public interface IEntityFrameworkCoreSession :
    IRelationDatabaseTransactionalSession<Guid?>, IDisposable, IAsyncDisposable
{
    /// <summary>
    ///     Saves all changes made in the session context asynchronously.
    /// </summary>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>A task representing the asynchronous save operation.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Creates the specified identifiable entity asynchronously.
    /// </summary>
    /// <typeparam name="TIdentifiableEntity">The entity type to create.</typeparam>
    /// <param name="entity">The entity instance to create.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>A task representing the asynchronous create operation.</returns>
    Task CreateAsync<TIdentifiableEntity>(
        TIdentifiableEntity entity,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity;

    /// <summary>
    ///     Updates the specified identifiable entity asynchronously.
    /// </summary>
    /// <typeparam name="TIdentifiableEntity">The entity type to update.</typeparam>
    /// <param name="entity">The entity instance to update.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>A task representing the asynchronous update operation.</returns>
    Task UpdateAsync<TIdentifiableEntity>(
        TIdentifiableEntity entity,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity;

    /// <summary>
    ///     Deletes the identifiable entity with the specified identifier asynchronously.
    /// </summary>
    /// <typeparam name="TIdentifiableEntity">The entity type to delete.</typeparam>
    /// <param name="id">The identifier of the entity to delete.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>A task representing the asynchronous delete operation.</returns>
    Task DeleteAsync<TIdentifiableEntity>(
        Guid id,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity;

    /// <summary>
    ///     Tries to retrieve an identifiable entity by its identifier asynchronously.
    /// </summary>
    /// <typeparam name="TIdentifiableEntity">The entity type to retrieve.</typeparam>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="asNoTracking">Whether to bypass change tracking.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>The entity if found; otherwise, null.</returns>
    Task<TIdentifiableEntity?> TryGetByIdAsync<TIdentifiableEntity>(
        Guid id,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity;

    /// <summary>
    ///     Tries to retrieve a tenant-aware entity by its identifier and tenant identifier asynchronously.
    /// </summary>
    /// <typeparam name="TTenantifiableEntity">The tenant-aware entity type to retrieve.</typeparam>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="asNoTracking">Whether to bypass change tracking.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>The entity if found; otherwise, null.</returns>
    Task<TTenantifiableEntity?> TryGetByIdAsync<TTenantifiableEntity>(
        Guid id,
        string? tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TTenantifiableEntity : class, ITenantifiableEntity;

    /// <summary>
    ///     Gets an identifiable entity by its identifier asynchronously, throwing if not found.
    /// </summary>
    /// <typeparam name="TIdentifiableEntity">The entity type to retrieve.</typeparam>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="asNoTracking">Whether to bypass change tracking.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>The found entity.</returns>
    Task<TIdentifiableEntity> GetByIdAsync<TIdentifiableEntity>(
        Guid id,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity;

    /// <summary>
    ///     Gets a tenant-aware entity by its identifier and tenant identifier asynchronously, throwing if not found.
    /// </summary>
    /// <typeparam name="TTenantifiableEntity">The tenant-aware entity type to retrieve.</typeparam>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="asNoTracking">Whether to bypass change tracking.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>The found entity.</returns>
    Task<TTenantifiableEntity> GetByIdAsync<TTenantifiableEntity>(
        Guid id,
        string? tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TTenantifiableEntity : class, ITenantifiableEntity;

    /// <summary>
    ///     Creates a query over identifiable entities.
    /// </summary>
    /// <typeparam name="TIdentifiableEntity">The entity type to query.</typeparam>
    /// <param name="asNoTracking">Whether to bypass change tracking.</param>
    /// <param name="cancellationToken">A token to observe while creating the query.</param>
    /// <returns>A queryable over the entity type.</returns>
    IQueryable<TIdentifiableEntity> Query<TIdentifiableEntity>(
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TIdentifiableEntity : class, IIdentifiableEntity;

    /// <summary>
    ///     Creates a tenant-filtered query over tenant-aware entities.
    /// </summary>
    /// <typeparam name="TTenantifiableEntity">The tenant-aware entity type to query.</typeparam>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="asNoTracking">Whether to bypass change tracking.</param>
    /// <param name="cancellationToken">A token to observe while creating the query.</param>
    /// <returns>A queryable over the entity type.</returns>
    IQueryable<TTenantifiableEntity> Query<TTenantifiableEntity>(
        string? tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default
    ) where TTenantifiableEntity : class, ITenantifiableEntity;
}