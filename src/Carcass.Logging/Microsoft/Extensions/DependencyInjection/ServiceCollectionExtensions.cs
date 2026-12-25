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
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Logging.Adapters;
using Carcass.Logging.Adapters.Abstracts;
using Carcass.Logging.Enrichment;
using Carcass.Logging.Options;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Provides extension methods for registering logging-related services in an instance of
///     <see cref="IServiceCollection" />.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Adds a Carcass logger adapter factory to the specified service collection.
    /// </summary>
    /// <param name="services">The service collection to which the logger adapter factory will be added.</param>
    /// <param name="configure">An optional redaction options configuration callback.</param>
    /// <returns>The updated service collection with the logger adapter factory added.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the <paramref name="services" /> parameter is null.</exception>
    public static IServiceCollection AddCarcassLoggerAdapterFactory(
        this IServiceCollection services,
        Action<LoggingRedactionOptions>? configure = null
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        LoggingRedactionOptions options = new();
        configure?.Invoke(options);
        services.AddSingleton(options);
        services.AddSingleton<ILoggerAdapterFactory>(serviceProvider => new LoggerAdapterFactory(
                serviceProvider.GetRequiredService<ILoggerFactory>(),
                options
            )
        );
        services.TryAddScoped<LoggingScopeEnricher>(serviceProvider => new LoggingScopeEnricher(
                serviceProvider.GetService<ICorrelationIdAccessor>(),
                serviceProvider.GetService<ITenantIdAccessor>(),
                serviceProvider.GetService<IUserIdAccessor>()
            )
        );

        return services;
    }
}