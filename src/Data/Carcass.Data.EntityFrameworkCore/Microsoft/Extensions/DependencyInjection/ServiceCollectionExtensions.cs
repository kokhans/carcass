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
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Data.Core.EventSourcing.Checkpoints.Repositories.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Snapshotting.Repositories.Abstracts;
using Carcass.Data.Core.Inbox.Abstracts;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.Data.Core.Tenancy;
using Carcass.Data.Core.Tenancy.Abstracts;
using Carcass.Data.Core.UnitsOfWork.Abstracts;
using Carcass.Data.EntityFrameworkCore.Checkpoints;
using Carcass.Data.EntityFrameworkCore.DbContexts.Abstracts;
using Carcass.Data.EntityFrameworkCore.EventStores;
using Carcass.Data.EntityFrameworkCore.Inbox;
using Carcass.Data.EntityFrameworkCore.Outbox;
using Carcass.Data.EntityFrameworkCore.Sessions;
using Carcass.Data.EntityFrameworkCore.Sessions.Abstracts;
using Carcass.Data.EntityFrameworkCore.Snapshotting;
using Carcass.Data.EntityFrameworkCore.Tenancy;
using Carcass.Data.EntityFrameworkCore.Tenancy.Abstracts;
using Carcass.Data.EntityFrameworkCore.UnitsOfWork;
using Microsoft.EntityFrameworkCore;

// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

// ReSharper disable once UnusedType.Global
/// <summary>
///     Provides extension methods for configuring services related to Entity Framework Core sessions
///     in an ASP.NET Core Dependency Injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    // ReSharper disable once UnusedMember.Global
    /// <summary>
    ///     Adds the Entity Framework Core session services to the specified IServiceCollection
    ///     for the specified DbContext type.
    /// </summary>
    /// <typeparam name="TDbContext">
    ///     The type of the DbContext to be used with the Entity Framework Core session.
    /// </typeparam>
    /// <param name="services">
    ///     The IServiceCollection to which the Entity Framework Core session services are added.
    /// </param>
    /// <returns>
    ///     The updated IServiceCollection with the Entity Framework Core session services registered.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown if the <paramref name="services" /> parameter is null.
    /// </exception>
    public static IServiceCollection AddCarcassEntityFrameworkCoreSession<TDbContext>(
        this IServiceCollection services
    ) where TDbContext : EntityFrameworkCoreDbContext<TDbContext>
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services
            .AddScoped<IEntityFrameworkCoreSession, EntityFrameworkCoreSession<TDbContext>>();
    }

    /// <summary>
    ///     Registers the Entity Framework Core unit of work for the specified DbContext type.
    /// </summary>
    /// <typeparam name="TDbContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEntityFrameworkCoreUnitOfWork<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<IUnitOfWork, EntityFrameworkCoreUnitOfWork<TDbContext>>();
    }

    /// <summary>
    ///     Registers the Entity Framework Core event store for the specified DbContext type.
    /// </summary>
    /// <typeparam name="TDbContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEntityFrameworkCoreEventStore<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<IEventStore>(serviceProvider => new EntityFrameworkCoreEventStore<TDbContext>(
                serviceProvider.GetRequiredService<TDbContext>(),
                serviceProvider.GetService<ITenantIdAccessor>()
            )
        );
    }

    /// <summary>
    ///     Registers the Entity Framework Core snapshot repository for the specified DbContext type.
    /// </summary>
    /// <typeparam name="TDbContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEntityFrameworkCoreSnapshotRepository<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<ISnapshotRepository>(serviceProvider => new EntityFrameworkCoreSnapshotRepository<TDbContext>(
                serviceProvider.GetRequiredService<TDbContext>(),
                serviceProvider.GetService<ITenantIdAccessor>(),
                serviceProvider.GetService<TimeProvider>()
            )
        );
    }

    /// <summary>
    ///     Registers the Entity Framework Core checkpoint repository for the specified DbContext type.
    /// </summary>
    /// <typeparam name="TDbContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEntityFrameworkCoreCheckpointRepository<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<ICheckpointRepository>(serviceProvider => new EntityFrameworkCoreCheckpointRepository<TDbContext>(
                serviceProvider.GetRequiredService<TDbContext>(),
                serviceProvider.GetService<ITenantIdAccessor>()
            )
        );
    }

    /// <summary>
    ///     Registers the Entity Framework Core outbox store for the specified DbContext type.
    /// </summary>
    /// <typeparam name="TDbContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEntityFrameworkCoreOutboxStore<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<IOutboxStore, EntityFrameworkCoreOutboxStore<TDbContext>>();
    }

    /// <summary>
    ///     Registers the Entity Framework Core inbox store for the specified DbContext type.
    /// </summary>
    /// <typeparam name="TDbContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEntityFrameworkCoreInboxStore<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<IInboxStore>(serviceProvider => new EntityFrameworkCoreInboxStore<TDbContext>(
                serviceProvider.GetRequiredService<TDbContext>(),
                serviceProvider.GetService<TimeProvider>()
            )
        );
    }

    /// <summary>
    ///     Registers the Entity Framework Core tenant DbContext factory.
    /// </summary>
    /// <typeparam name="TDbContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="optionsFactory">The factory that creates context options for a tenant.</param>
    /// <param name="contextFactory">The factory that creates the context from options.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEntityFrameworkCoreTenantDbContextFactory<TDbContext>(
        this IServiceCollection services,
        Func<TenantDataOptions, DbContextOptions<TDbContext>> optionsFactory,
        Func<DbContextOptions<TDbContext>, TDbContext> contextFactory
    ) where TDbContext : DbContext
    {
        ArgumentVerifier.NotNull(services, nameof(services));
        ArgumentVerifier.NotNull(optionsFactory, nameof(optionsFactory));
        ArgumentVerifier.NotNull(contextFactory, nameof(contextFactory));

        return services.AddScoped<IEntityFrameworkCoreTenantDbContextFactory<TDbContext>>(serviceProvider =>
            new EntityFrameworkCoreTenantDbContextFactory<TDbContext>(
                serviceProvider.GetRequiredService<ITenantDataOptionsProvider>(),
                optionsFactory,
                contextFactory
            )
        );
    }
}