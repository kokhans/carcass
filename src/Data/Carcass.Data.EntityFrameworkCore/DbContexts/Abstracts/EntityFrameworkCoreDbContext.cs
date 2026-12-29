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

using System.Text.Json;
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Accessors.CorrelationId;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Audit;
using Carcass.Data.Core.Tenancy;
using Carcass.Data.EntityFrameworkCore.Audit;
using Carcass.Data.EntityFrameworkCore.Extensions;
using Carcass.Data.EntityFrameworkCore.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

// ReSharper disable VirtualMemberCallInConstructor

namespace Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;

/// <summary>
///     Represents an abstract DbContext implementation with additional configurations
///     and behavior for Entity Framework Core. This class is designed to streamline
///     integration with common patterns such as auditing and entity configurations.
/// </summary>
/// <typeparam name="TDbContext">
///     The specific type of DbContext that inherits from this base class.
/// </typeparam>
public abstract class EntityFrameworkCoreDbContext<TDbContext> : DbContext, ITenantDbContext
    where TDbContext : DbContext
{
    /// <summary>
    ///     Represents the options used to configure the current database context.
    /// </summary>
    /// <remarks>
    ///     This variable is essential for managing and applying database configuration settings.
    ///     It is set during the construction of the database context and provides access to the
    ///     configuration and extensions required while initializing or configuring the database context.
    /// </remarks>
    private readonly DbContextOptions<TDbContext> _dbContextOptions;

    /// <summary>
    ///     The injected time provider.
    /// </summary>
    private readonly TimeProvider? _timeProvider;

    /// <summary>
    ///     The injected user identifier accessor.
    /// </summary>
    private readonly IUserIdAccessor? _userIdAccessor;

    /// <summary>
    ///     The injected serialization provider.
    /// </summary>
    private readonly ISerializationProvider? _serializationProvider;

    /// <summary>
    ///     The injected correlation identifier accessor.
    /// </summary>
    private readonly ICorrelationIdAccessor? _correlationIdAccessor;

    /// <summary>
    ///     The tenant data options supplied directly to the context.
    /// </summary>
    private readonly TenantDataOptions? _tenantDataOptions;

    /// <summary>
    ///     The tenant identifier accessor used by query filters and interceptors.
    /// </summary>
    private readonly ITenantIdAccessor? _tenantIdAccessor;

    /// <summary>
    ///     Represents an abstract base class for an Entity Framework Core database context
    ///     with built-in support for audit logging and model configuration extensions.
    /// </summary>
    /// <param name="options">The options used to configure the database context.</param>
    protected EntityFrameworkCoreDbContext(DbContextOptions<TDbContext> options)
        : this(options, null, null, null, null)
    {
    }

    /// <summary>
    ///     Represents an abstract base class for an Entity Framework Core database context
    ///     with built-in support for audit logging and model configuration extensions.
    /// </summary>
    /// <param name="options">The options used to configure the database context.</param>
    /// <param name="timeProvider">The time provider used for audit timestamps.</param>
    /// <param name="userIdAccessor">The user identifier accessor used for audit metadata.</param>
    /// <param name="serializationProvider">The serialization provider used to configure audit entry serialization.</param>
    /// <param name="correlationIdAccessor">The correlation identifier accessor used for audit metadata.</param>
    /// <param name="tenantDataOptions">The optional tenant data options.</param>
    /// <param name="tenantIdAccessor">The optional ambient tenant identifier accessor.</param>
    protected EntityFrameworkCoreDbContext(
        DbContextOptions<TDbContext> options,
        TimeProvider? timeProvider,
        IUserIdAccessor? userIdAccessor,
        ISerializationProvider? serializationProvider,
        ICorrelationIdAccessor? correlationIdAccessor,
        TenantDataOptions? tenantDataOptions = null,
        ITenantIdAccessor? tenantIdAccessor = null
    ) : base(options)
    {
        _dbContextOptions = options;
        _timeProvider = timeProvider;
        _userIdAccessor = userIdAccessor;
        _serializationProvider = serializationProvider;
        _correlationIdAccessor = correlationIdAccessor;
        _tenantDataOptions = tenantDataOptions;
        _tenantIdAccessor = tenantIdAccessor;

        ChangeTracker.LazyLoadingEnabled = false;
    }

    /// <summary>
    ///     Gets the tenant data options for the context.
    /// </summary>
    public TenantDataOptions? TenantDataOptions =>
        _tenantDataOptions ?? _dbContextOptions.FindTenantDataOptionsExtension()?.Options;

    /// <summary>
    ///     Gets the current tenant identifier used by query filters.
    /// </summary>
    public string? CurrentTenantId =>
        _tenantIdAccessor?.TryGetTenantId() ?? TenantDataOptions?.TenantId;

    /// <summary>
    ///     Configures the database context with additional options or behaviors.
    /// </summary>
    /// <param name="optionsBuilder">The builder used to configure the database context options.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when a required configuration argument is null.
    /// </exception>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);

        optionsBuilder.ReplaceService<IModelCacheKeyFactory, TenantModelCacheKeyFactory>();
        optionsBuilder.AddInterceptors(
            new TenantIsolationInterceptor(() => CurrentTenantId),
            new SoftDeleteInterceptor()
        );

        AuditOptionsExtension? auditEntryOptionsExtension =
            optionsBuilder.Options.FindAuditOptionsExtension();

        if (auditEntryOptionsExtension is not null)
            optionsBuilder.AddInterceptors(new AuditInterceptor(
                _timeProvider ?? TimeProvider.System,
                _userIdAccessor ?? new NullableUserIdAccessor(),
                _correlationIdAccessor ?? new NullableCorrelationIdAccessor(),
                auditEntryOptionsExtension,
                () => CurrentTenantId,
                new AuditValueRedactor()
            ));
    }

    /// <summary>
    ///     Configures the model for the context by defining entity relationships, conventions, and other configurations.
    /// </summary>
    /// <param name="modelBuilder">
    ///     An instance of <see cref="ModelBuilder" /> used to construct the model for the database
    ///     context.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="modelBuilder" /> parameter is null.</exception>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        AuditOptionsExtension? auditEntryOptionsExtension =
            _dbContextOptions.FindAuditOptionsExtension();

        if (auditEntryOptionsExtension is not null && auditEntryOptionsExtension.UseAuditEntry)
            modelBuilder.Entity<AuditEntry>(etb =>
            {
                AuditEntryConfiguration configuration = new(
                    _serializationProvider ?? new SystemTextJsonProvider(new JsonSerializerOptions()),
                    auditEntryOptionsExtension
                );
                configuration.Configure(etb);
            });

        modelBuilder.ApplyEntityConfigurations(GetType().Assembly);
        modelBuilder.ApplyCarcassDataModel();
        modelBuilder.ApplyIsDeletedQueryFilter();
        modelBuilder.ApplyTenantQueryFilter(this);
        if (TenantDataOptions is
                {IsolationMode: TenantIsolationMode.SchemaPerTenant, SchemaName: not null} tenantOptions &&
            !string.IsNullOrWhiteSpace(tenantOptions.SchemaName))
            modelBuilder.HasDefaultSchema(tenantOptions.SchemaName);
    }
}