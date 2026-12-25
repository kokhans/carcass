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
using Carcass.Data.Core.Tenancy;
using Carcass.Data.Core.Tenancy.Abstracts;
using Carcass.Data.EntityFrameworkCore.Tenancy.Abstracts;
using Microsoft.EntityFrameworkCore;

namespace Carcass.Data.EntityFrameworkCore.Tenancy;

/// <summary>
///     Creates Entity Framework Core contexts for tenant data options.
/// </summary>
/// <typeparam name="TDbContext">The DbContext type.</typeparam>
public sealed class EntityFrameworkCoreTenantDbContextFactory<TDbContext> :
    IEntityFrameworkCoreTenantDbContextFactory<TDbContext>
    where TDbContext : DbContext
{
    private readonly ITenantDataOptionsProvider _tenantDataOptionsProvider;
    private readonly Func<TenantDataOptions, DbContextOptions<TDbContext>> _optionsFactory;
    private readonly Func<DbContextOptions<TDbContext>, TDbContext> _contextFactory;

    /// <summary>
    ///     Creates a tenant DbContext factory.
    /// </summary>
    /// <param name="tenantDataOptionsProvider">The tenant data options provider.</param>
    /// <param name="optionsFactory">The factory that creates context options for a tenant.</param>
    /// <param name="contextFactory">The factory that creates the context from options.</param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    public EntityFrameworkCoreTenantDbContextFactory(
        ITenantDataOptionsProvider tenantDataOptionsProvider,
        Func<TenantDataOptions, DbContextOptions<TDbContext>> optionsFactory,
        Func<DbContextOptions<TDbContext>, TDbContext> contextFactory
    )
    {
        ArgumentVerifier.NotNull(tenantDataOptionsProvider, nameof(tenantDataOptionsProvider));
        ArgumentVerifier.NotNull(optionsFactory, nameof(optionsFactory));
        ArgumentVerifier.NotNull(contextFactory, nameof(contextFactory));

        _tenantDataOptionsProvider = tenantDataOptionsProvider;
        _optionsFactory = optionsFactory;
        _contextFactory = contextFactory;
    }

    /// <summary>
    ///     Creates a context for the specified tenant data options.
    /// </summary>
    /// <param name="options">The tenant data options.</param>
    /// <returns>The tenant context.</returns>
    public TDbContext CreateDbContext(TenantDataOptions options)
    {
        ArgumentVerifier.NotNull(options, nameof(options));
        options.Validate();

        DbContextOptions<TDbContext> contextOptions = _optionsFactory(options);
        return _contextFactory(contextOptions);
    }

    /// <summary>
    ///     Creates a context for the specified tenant identifier.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <returns>The tenant context.</returns>
    public TDbContext CreateDbContext(string tenantId)
    {
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new ArgumentException("Tenant identifier cannot be empty.", nameof(tenantId));

        return CreateDbContext(_tenantDataOptionsProvider.Get(tenantId));
    }

    /// <summary>
    ///     Creates a context for the current ambient tenant.
    /// </summary>
    /// <returns>The tenant context.</returns>
    public TDbContext CreateDbContextForCurrentTenant() =>
        CreateDbContext(_tenantDataOptionsProvider.GetCurrent());
}