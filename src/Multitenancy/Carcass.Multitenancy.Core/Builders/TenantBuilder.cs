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
using Carcass.Multitenancy.Core.Accessors;
using Carcass.Multitenancy.Core.Accessors.Abstracts;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.Options.Abstracts;
using Carcass.Multitenancy.Core.Providers;
using Carcass.Multitenancy.Core.Providers.Abstracts;
using Carcass.Multitenancy.Core.ResolutionStrategies.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Carcass.Multitenancy.Core.Stores.Abstracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

// ReSharper disable UnusedMember.Global

namespace Carcass.Multitenancy.Core.Builders;

/// <summary>
///     Configures native dependency injection registrations for multitenancy.
/// </summary>
/// <typeparam name="TTenant">The tenant type.</typeparam>
public sealed class TenantBuilder<TTenant> where TTenant : class, ITenant
{
    private readonly IServiceCollection _services;

    /// <summary>
    ///     Registers the core multitenancy services and tenant provider.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public TenantBuilder(IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        services.TryAddSingleton<TenantAccessor<TTenant>>();
        services.TryAddSingleton<ITenantAccessor<TTenant>>(serviceProvider =>
            serviceProvider.GetRequiredService<TenantAccessor<TTenant>>()
        );
        services.TryAddSingleton<ITenantScopeFactory<TTenant>>(serviceProvider =>
            serviceProvider.GetRequiredService<TenantAccessor<TTenant>>()
        );
        services.RemoveAll<ITenantIdAccessor>();
        services.AddSingleton<ITenantIdAccessor>(serviceProvider =>
            serviceProvider.GetRequiredService<TenantAccessor<TTenant>>()
        );
        services.TryAddSingleton<TenantResolutionOptions>();
        services.TryAddTransient(serviceProvider => new TenantProvider<TTenant>(
                serviceProvider.GetServices<ITenantResolutionStrategy>(),
                serviceProvider.GetRequiredService<ITenantStore<TTenant>>(),
                serviceProvider.GetRequiredService<TenantResolutionOptions>()
            )
        );
        services.TryAddTransient<ITenantProvider<TTenant>>(serviceProvider =>
            serviceProvider.GetRequiredService<TenantProvider<TTenant>>()
        );

        _services = services;
    }

    /// <summary>
    ///     Registers a tenant resolution strategy.
    /// </summary>
    /// <typeparam name="TTenantResolutionStrategy">The strategy type.</typeparam>
    /// <param name="lifetime">The strategy lifetime.</param>
    /// <returns>The same builder instance.</returns>
    public TenantBuilder<TTenant> WithTenantResolutionStrategy<TTenantResolutionStrategy>(
        ServiceLifetime lifetime = ServiceLifetime.Singleton
    ) where TTenantResolutionStrategy : ITenantResolutionStrategy
    {
        _services.Add(ServiceDescriptor.Describe(
                typeof(ITenantResolutionStrategy),
                typeof(TTenantResolutionStrategy),
                lifetime
            )
        );

        return this;
    }

    /// <summary>
    ///     Registers a tenant store.
    /// </summary>
    /// <typeparam name="TTenantStore">The tenant store type.</typeparam>
    /// <param name="lifetime">The store lifetime.</param>
    /// <returns>The same builder instance.</returns>
    public TenantBuilder<TTenant> WithTenantStore<TTenantStore>(
        ServiceLifetime lifetime = ServiceLifetime.Singleton
    ) where TTenantStore : ITenantStore<TTenant>
    {
        _services.Add(ServiceDescriptor.Describe(
                typeof(ITenantStore<TTenant>),
                typeof(TTenantStore),
                lifetime
            )
        );

        return this;
    }

    /// <summary>
    ///     Configures tenant resolution strictness.
    /// </summary>
    /// <param name="options">The tenant resolution options.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options" /> is null.</exception>
    public TenantBuilder<TTenant> WithTenantResolutionOptions(TenantResolutionOptions options)
    {
        ArgumentVerifier.NotNull(options, nameof(options));

        _services.AddSingleton(options);

        return this;
    }

    /// <summary>
    ///     Registers tenant options backed by a factory.
    /// </summary>
    /// <typeparam name="TOptions">The options type.</typeparam>
    /// <param name="optionsFactory">The factory that creates options for a tenant.</param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="optionsFactory" /> is null.</exception>
    public TenantBuilder<TTenant> WithTenantOptions<TOptions>(Func<string, TOptions> optionsFactory)
        where TOptions : class
    {
        ArgumentVerifier.NotNull(optionsFactory, nameof(optionsFactory));

        _services.AddSingleton<ITenantOptions<TOptions>>(new TenantOptions<TOptions>(optionsFactory));

        return this;
    }

    /// <summary>
    ///     Registers tenant options bound from configuration sections keyed by tenant identifier.
    /// </summary>
    /// <typeparam name="TOptions">The options type.</typeparam>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="sectionPath">
    ///     The configuration section path whose child keys are tenant identifiers.
    /// </param>
    /// <returns>The same builder instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="configuration" /> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="sectionPath" /> is empty.</exception>
    public TenantBuilder<TTenant> WithTenantOptions<TOptions>(
        IConfiguration configuration,
        string sectionPath
    ) where TOptions : class
    {
        ArgumentVerifier.NotNull(configuration, nameof(configuration));
        if (string.IsNullOrWhiteSpace(sectionPath))
            throw new ArgumentException("Configuration section path cannot be empty.", nameof(sectionPath));

        return WithTenantOptions<TOptions>(tenantId =>
            {
                IConfigurationSection section = configuration.GetSection($"{sectionPath}:{tenantId}");
                if (!section.Exists())
                    throw new InvalidOperationException(
                        $"Tenant options section '{section.Path}' for tenant '{tenantId}' was not found."
                    );

                return section.Get<TOptions>()
                    ?? throw new InvalidOperationException(
                        $"Tenant options for tenant '{tenantId}' could not be bound to '{typeof(TOptions).Name}'."
                    );
            }
        );
    }
}