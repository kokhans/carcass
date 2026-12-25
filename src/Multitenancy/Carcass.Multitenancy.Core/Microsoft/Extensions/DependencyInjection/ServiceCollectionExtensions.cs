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
using Carcass.Multitenancy.Core.Builders;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Stores;
using Carcass.Multitenancy.Core.Stores.Abstracts;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Registers multitenancy services in a native dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Registers the in-memory tenant store.
    /// </summary>
    /// <typeparam name="TTenant">The tenant type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public static IServiceCollection AddCarcassInMemoryTenantStore<TTenant>(
        this IServiceCollection services
    ) where TTenant : class, ITenant
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return services.AddSingleton<ITenantStore<TTenant>, InMemoryTenantStore<TTenant>>();
    }

    /// <summary>
    ///     Registers the tenant provider and ambient tenant context.
    /// </summary>
    /// <typeparam name="TTenant">The tenant type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public static IServiceCollection AddCarcassTenantProvider<TTenant>(
        this IServiceCollection services
    ) where TTenant : class, ITenant
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        _ = new TenantBuilder<TTenant>(services);

        return services;
    }

    /// <summary>
    ///     Configures multitenancy registrations for the specified tenant type.
    /// </summary>
    /// <typeparam name="TTenant">The tenant type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>A multitenancy registration builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public static TenantBuilder<TTenant> AddCarcassMultitenancy<TTenant>(
        this IServiceCollection services
    ) where TTenant : class, ITenant
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        return new TenantBuilder<TTenant>(services);
    }
}