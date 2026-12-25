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
using Carcass.Core.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.SignalR.Connections;
using Carcass.SignalR.Connections.Abstracts;
using Carcass.SignalR.Filters;
using Carcass.SignalR.Metrics;
using Carcass.SignalR.Options;
using Carcass.SignalR.Outbox;
using Carcass.SignalR.Outbox.Abstracts;
using Carcass.SignalR.Providers;
using Carcass.SignalR.Publishers;
using Carcass.SignalR.Publishers.Abstracts;
using Carcass.SignalR.Validation;
using Carcass.SignalR.Validation.Abstracts;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection.Extensions;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Provides extension methods for registering Carcass SignalR services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Registers the Carcass SignalR core services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">An optional options configuration callback.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public static IServiceCollection AddCarcassSignalR(
        this IServiceCollection services,
        Action<CarcassSignalROptions>? configure = null
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        CarcassSignalROptions options = new();
        configure?.Invoke(options);
        services.AddSingleton(options);
        services.AddSignalR(signalR => signalR.AddFilter<CarcassHubErrorFilter>());
        services.TryAddSingleton<IHubConnectionTracker, HubConnectionTracker>();
        services.TryAddSingleton<HubMetrics>();
        services.TryAddSingleton<IHubMetrics>(serviceProvider => serviceProvider.GetRequiredService<HubMetrics>());
        services.TryAddSingleton<IHubMessageValidator, HubMessageValidator>();
        services.TryAddTransient<CarcassHubErrorFilter>();
        services.AddSingleton<IUserIdProvider, TenantHubUserIdProvider>();
        services.AddScoped<IHubOutboxDispatcher>(serviceProvider => new HubOutboxDispatcher(
                serviceProvider,
                serviceProvider.GetRequiredService<ISerializationProvider>(),
                serviceProvider.GetService<IHubMetrics>(),
                serviceProvider.GetService<CarcassSignalROptions>()
            )
        );

        return services;
    }

    /// <summary>
    ///     Registers tenant-scoped SignalR filters for the specified tenant type.
    /// </summary>
    /// <typeparam name="TTenant">The tenant type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public static IServiceCollection AddCarcassSignalRTenant<TTenant>(this IServiceCollection services)
        where TTenant : class, ITenant
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        services.AddSignalR(signalR => signalR.AddFilter<TenantHubFilter<TTenant>>());
        services.TryAddTransient<TenantHubFilter<TTenant>>();

        return services;
    }

    /// <summary>
    ///     Registers a typed SignalR publisher for the specified hub.
    /// </summary>
    /// <typeparam name="THub">The hub type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public static IServiceCollection AddCarcassSignalRPublisher<THub>(this IServiceCollection services)
        where THub : Hub
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        services.AddSingleton<IHubPublisher<THub>>(serviceProvider => new HubPublisher<THub>(
                serviceProvider.GetRequiredService<IHubContext<THub>>(),
                serviceProvider.GetService<IHubConnectionTracker>(),
                serviceProvider.GetService<IHubMetrics>(),
                serviceProvider.GetService<ITenantIdAccessor>(),
                serviceProvider.GetService<IHubMessageValidator>(),
                serviceProvider.GetService<IOutboxStore>(),
                serviceProvider.GetService<ISerializationProvider>(),
                serviceProvider.GetService<TimeProvider>(),
                serviceProvider.GetService<CarcassSignalROptions>()
            )
        );

        return services;
    }
}