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

using System.Threading.RateLimiting;
using Carcass.Core;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Http.Accessors.CorrelationId;
using Carcass.Http.Accessors.UserId;
using Carcass.Http.Accessors.UserId.Abstracts;
using Carcass.Http.Options;
using Carcass.Http.Providers.UserId;
using Carcass.Http.Providers.UserId.Abstracts;
using Carcass.Http.Settings;
using Carcass.Logging.Adapters.Abstracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

// ReSharper disable once UnusedType.Global
/// <summary>
///     Provides extension methods for registering services related to Carcass MVC Core functionality
///     into the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Registers the HttpUserIdentityProvider services, settings, and related dependencies into the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the dependencies to.</param>
    /// <param name="settings">The settings required to configure the HttpUserIdentityProvider.</param>
    /// <returns>The original service collection with the registered dependencies.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="services" /> or <paramref name="settings" /> is null.
    /// </exception>
    public static IServiceCollection AddCarcassHttpUserIdentityProvider(
        this IServiceCollection services,
        HttpUserIdentityProviderSettings settings
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));
        ArgumentVerifier.NotNull(settings, nameof(settings));

        services.TryAddScoped<IHttpUserIdentityProviderFactory>(serviceProvider =>
            new HttpUserIdentityProviderFactory(
                serviceProvider.GetRequiredService<ILoggerAdapterFactory>(),
                serviceProvider.GetService<IHttpContextAccessor>(),
                serviceProvider.GetService<IHttpUserIdentityProvider>()
            )
        );
        services.AddSingleton(settings);
        services.TryAddScoped<IHttpUserIdentityProvider, HttpUserIdentityProvider>();
        services.AddHttpContextAccessor();

        return services;
    }

    /// <summary>
    ///     Registers the HTTP-specific user ID accessor implementations in the service collection.
    /// </summary>
    /// <param name="services">The service collection to which the required services are added.</param>
    /// <returns>The updated service collection with the user ID accessor services registered.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    public static IServiceCollection AddCarcassHttpUserIdAccessor(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        RegisterHttpUserIdAccessor(services);
        return services;
    }

    /// <summary>
    ///     Registers the Carcass HTTP pipeline services from the "Carcass:Http" configuration section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="configure">An optional options configuration callback.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when options are invalid.</exception>
    public static IServiceCollection AddCarcassHttp(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<CarcassHttpOptions>? configure = null
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));
        ArgumentVerifier.NotNull(configuration, nameof(configuration));

        CarcassHttpOptions options = new();
        configuration.GetSection(CarcassHttpOptions.SectionName).Bind(options);
        configure?.Invoke(options);

        return AddCarcassHttpCore(services, options);
    }

    /// <summary>
    ///     Registers the Carcass HTTP pipeline services configured by code.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">An optional options configuration callback.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when options are invalid.</exception>
    public static IServiceCollection AddCarcassHttp(
        this IServiceCollection services,
        Action<CarcassHttpOptions>? configure = null
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));

        CarcassHttpOptions options = new();
        configure?.Invoke(options);

        return AddCarcassHttpCore(services, options);
    }

    private static IServiceCollection AddCarcassHttpCore(
        IServiceCollection services,
        CarcassHttpOptions options
    )
    {
        CarcassHttpOptionsValidator.ValidateOrThrow(options);

        services.AddSingleton(options);
        services.AddSingleton<IOptions<CarcassHttpOptions>>(Microsoft.Extensions.Options.Options.Create(options));
        services.TryAddSingleton<IValidateOptions<CarcassHttpOptions>, CarcassHttpOptionsValidator>();
        services.AddHttpContextAccessor();
        services.AddProblemDetails();
        services.AddCors();
        services.TryAddScoped<ICorrelationIdAccessor, HttpCorrelationIdAccessor>();
        RegisterHttpUserIdAccessor(services);
        if (options.EnableHealthChecks)
            services.AddHealthChecks();
        if (options.EnableOutputCache)
            services.AddOutputCache();
        if (options.EnableResponseCompression)
            services.AddResponseCompression(compression => compression.EnableForHttps = true);
        if (options.EnableRateLimiting)
        {
            int permitLimit = options.RateLimitPermitLimit;
            TimeSpan window = TimeSpan.FromSeconds(options.RateLimitWindowSeconds);
            services.AddRateLimiter(limiter => limiter.GlobalLimiter =
                PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = window,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        }
                    )
                )
            );
        }

        return services;
    }

    private static void RegisterHttpUserIdAccessor(IServiceCollection services)
    {
        services.TryAddScoped<HttpUserIdAccessor>(serviceProvider =>
            new HttpUserIdAccessor(serviceProvider.GetService<IHttpUserIdentityProvider>())
        );
        services.RemoveAll<IUserIdAccessor>();
        services.AddScoped<IUserIdAccessor>(serviceProvider =>
            serviceProvider.GetRequiredService<HttpUserIdAccessor>()
        );
        services.RemoveAll<IHttpUserIdAccessor>();
        services.AddScoped<IHttpUserIdAccessor>(serviceProvider =>
            serviceProvider.GetRequiredService<HttpUserIdAccessor>()
        );
    }

    /// <summary>
    ///     Registers a CORS policy using the specified CORS options.
    /// </summary>
    /// <param name="services">The service collection to add CORS services to.</param>
    /// <param name="options">The CORS options containing allowed origins.</param>
    /// <param name="policyName">The name of the CORS policy to register.</param>
    /// <returns>The updated service collection.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="services" /> or <paramref name="options" /> is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when no allowed origins are configured or an origin is blank.
    /// </exception>
    public static IServiceCollection AddCarcassCors(
        this IServiceCollection services,
        CorsOptions options,
        string policyName = "Carcass"
    )
    {
        ArgumentVerifier.NotNull(services, nameof(services));
        ArgumentVerifier.NotNull(options, nameof(options));
        ArgumentVerifier.NotNull(policyName, nameof(policyName));

        if (options.AllowedOrigins is null || options.AllowedOrigins.Length == 0)
            throw new ArgumentException("At least one allowed origin must be configured.", nameof(options));
        if (options.AllowedOrigins.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Allowed origins cannot be null or whitespace.", nameof(options));

        if (options.AllowedHeaders.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Allowed headers cannot be null or whitespace.", nameof(options));
        if (options.AllowedMethods.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Allowed methods cannot be null or whitespace.", nameof(options));
        if (options.ExposedHeaders.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Exposed headers cannot be null or whitespace.", nameof(options));
        if (options.PreflightMaxAgeSeconds is < 0)
            throw new ArgumentException("Preflight max age cannot be negative.", nameof(options));

        services.AddCors(cors =>
            cors.AddPolicy(policyName, policy =>
                {
                    policy.WithOrigins(options.AllowedOrigins);
                    if (options.AllowedHeaders.Length == 0)
                        policy.AllowAnyHeader();
                    else
                        policy.WithHeaders(options.AllowedHeaders);
                    if (options.AllowedMethods.Length == 0)
                        policy.AllowAnyMethod();
                    else
                        policy.WithMethods(options.AllowedMethods);
                    if (options.ExposedHeaders.Length > 0)
                        policy.WithExposedHeaders(options.ExposedHeaders);
                    if (options.AllowCredentials)
                        policy.AllowCredentials();
                    if (options.PreflightMaxAgeSeconds is not null)
                        policy.SetPreflightMaxAge(TimeSpan.FromSeconds(options.PreflightMaxAgeSeconds.Value));
                }
            )
        );

        return services;
    }
}