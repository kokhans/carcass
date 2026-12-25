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
using Carcass.Core;
using Carcass.Core.Abstracts;
using Carcass.Core.Accessors.CorrelationId;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Core.Dependencies;
using Carcass.Core.Json.Providers;
using Carcass.Core.Json.Providers.Abstracts;
using Carcass.Core.Json.Settings;
using Carcass.Core.Locators;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Provides extension methods for the IServiceCollection interface
///     to register and configure Carcass-related dependencies and accessors.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Adds a <see cref="DependencyStore{TDependency}" /> to the service collection,
    ///     allowing for the management and registration of dependencies.
    /// </summary>
    /// <typeparam name="TDependency">The type of the dependency to be stored.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the dependency store to.</param>
    /// <param name="dependencyStore">The <see cref="DependencyStore{TDependency}" /> instance to be added.</param>
    /// <param name="dependencyResolverRegistrar">
    ///     An optional action to further configure or register additional dependencies within the service collection.
    /// </param>
    /// <returns>The updated <see cref="IServiceCollection" /> containing the added dependency store.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown if <paramref name="services" /> or <paramref name="dependencyStore" /> is <c>null</c>.
    /// </exception>
    public static IServiceCollection AddCarcassDependencyStore<TDependency>(
        this IServiceCollection services,
        DependencyStore<TDependency> dependencyStore,
        Action<IServiceCollection>? dependencyResolverRegistrar = null
    ) where TDependency : class
    {
        ArgumentVerifier.NotNull(services, nameof(services));
        ArgumentVerifier.NotNull(dependencyStore, nameof(dependencyStore));

        services.AddSingleton(dependencyStore);
        dependencyResolverRegistrar?.Invoke(services);

        return services;
    }

    /// <summary>
    ///     Adds a dependency resolver to the service collection for resolving dependencies of the specified type.
    /// </summary>
    /// <typeparam name="TDependency">The type of the dependency to resolve.</typeparam>
    /// <param name="services">The service collection to add the dependency resolver to.</param>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="services" /> argument is null.</exception>
    public static void AddCarcassDependencyResolver<TDependency>(this IServiceCollection services)
        where TDependency : class
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        services.AddSingleton<DependencyResolver<TDependency>>(sp => name =>
            sp.GetRequiredService<DependencyStore<TDependency>>().GetRequiredDependency(name)
        );
    }

    /// <summary>
    ///     Adds a default implementation of <see cref="IUserIdAccessor" /> that provides nullable user ID functionality
    ///     to the service collection.
    /// </summary>
    /// <param name="services">The service collection to which the nullable user ID accessor will be added.</param>
    /// <returns>The updated service collection with the nullable user ID accessor registered.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="services" /> argument is null.</exception>
    public static IServiceCollection AddCarcassNullableUserIdAccessor(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<IUserIdAccessor, NullableUserIdAccessor>();
    }

    /// <summary>
    ///     Adds an implementation of <see cref="ICorrelationIdAccessor" /> to the service collection that allows nullable
    ///     correlation ID access within the application.
    /// </summary>
    /// <param name="services">The service collection to which the implementation will be added.</param>
    /// <returns>The updated <see cref="IServiceCollection" /> with the registered nullable correlation ID accessor.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="services" /> argument is null.</exception>
    public static IServiceCollection AddCarcassNullableCorrelationIdAccessor(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<ICorrelationIdAccessor, NullableCorrelationIdAccessor>();
    }

    /// <summary>
    ///     Registers an implementation of <see cref="ITenantIdAccessor" /> as a singleton service in the dependency injection
    ///     container.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>The updated <see cref="IServiceCollection" /> to allow for fluent chaining of service registration methods.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="services" /> parameter is null.</exception>
    public static IServiceCollection AddCarcassNullableTenantIdAccessor(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddScoped<ITenantIdAccessor, NullableTenantIdAccessor>();
    }

    /// <summary>
    ///     Sets the global service provider instance used by the compatibility service locator.
    /// </summary>
    /// <param name="services">The service collection associated with the service provider. It must not be null.</param>
    /// <param name="serviceProvider">
    ///     The application's built <see cref="IServiceProvider" />. The collection does not build a duplicate provider.
    /// </param>
    /// <returns>The updated <see cref="IServiceCollection" />.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="services" /> or <paramref name="serviceProvider" /> is null.
    /// </exception>
    public static IServiceCollection AddCarcassServiceProviderLocator(
        this IServiceCollection services,
        IServiceProvider serviceProvider
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));
        ArgumentVerifier.NotNull(serviceProvider, nameof(serviceProvider));

        ServiceProviderLocator.Set(serviceProvider);

        return services;
    }

    /// <summary>
    ///     Removes a service descriptor of the specified type <typeparamref name="T" /> from the service collection.
    /// </summary>
    /// <typeparam name="T">The type of service to be removed.</typeparam>
    /// <param name="services">The service collection from which the service descriptor will be removed.</param>
    /// <returns>The updated <see cref="IServiceCollection" /> after the removal of the specified service descriptor.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="services" /> parameter is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown if a service descriptor for the specified type <typeparamref name="T" /> is not found in the collection.
    /// </exception>
    public static IServiceCollection RemoveServiceDescriptor<T>(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        ServiceDescriptor? serviceDescriptor = services.FirstOrDefault(sd => sd.ServiceType == typeof(T));
        if (serviceDescriptor is not null)
            services.Remove(serviceDescriptor);
        else
            throw new InvalidOperationException($"{nameof(ServiceDescriptor)} {nameof(T)} not found.");

        return services;
    }

    /// <summary>
    ///     Attempts to remove the service descriptor of the specified type from the service collection if it exists.
    /// </summary>
    /// <typeparam name="T">The type of the service descriptor to be removed.</typeparam>
    /// <param name="services">The service collection from which the service descriptor will be removed.</param>
    /// <returns>The modified service collection, with the target service descriptor removed if it was present.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the provided <paramref name="services" /> is null.</exception>
    public static IServiceCollection TryRemoveServiceDescriptor<T>(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        ServiceDescriptor? serviceDescriptor = services.FirstOrDefault(sd => sd.ServiceType == typeof(T));
        if (serviceDescriptor is not null)
            services.Remove(serviceDescriptor);

        return services;
    }

    /// <summary>
    ///     Adds the Carcass System.Text.Json provider to the dependency injection container.
    /// </summary>
    /// <param name="services">
    ///     The <see cref="IServiceCollection" /> instance to which the provider will be registered.
    /// </param>
    /// <param name="options">
    ///     Optional JSON serialization options to configure the behavior of the System.Text.Json provider.
    ///     If null, default configuration values will be used.
    /// </param>
    /// <returns>
    ///     The modified <see cref="IServiceCollection" /> instance with the Carcass System.Text.Json provider registered.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown if the <paramref name="services" /> parameter is null.
    /// </exception>
    public static IServiceCollection AddCarcassSystemTextJsonProvider(
        this IServiceCollection services,
        JsonSerializerOptions? options = null
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        SystemTextJsonProvider systemTextJsonProvider = new(
            options ?? SystemTextJsonSettings.Defaults()
        );

        return services
            .AddSingleton<ISerializationProvider>(systemTextJsonProvider)
            .AddSingleton<ISystemTextJsonProvider>(systemTextJsonProvider);
    }
}