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
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Registers ASP.NET Core multitenancy integration services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Registers ASP.NET Core multitenancy support and returns the core multitenancy builder.
    /// </summary>
    /// <typeparam name="TTenant">The tenant type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>A multitenancy registration builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public static TenantBuilder<TTenant> AddCarcassMultitenancyAspNetCore<TTenant>(
        this IServiceCollection services
    ) where TTenant : class, ITenant
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        return services.AddCarcassMultitenancy<TTenant>();
    }
}