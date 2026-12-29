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

using System.Diagnostics.CodeAnalysis;
using Carcass.Core;
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Data.Core.EventSourcing;
using Carcass.Data.Core.EventSourcing.Aggregates.Repositories.Abstracts;
using Carcass.Data.Core.EventSourcing.Aggregates.ResolutionStrategies;
using Carcass.Data.Core.EventSourcing.Aggregates.ResolutionStrategies.Abstracts;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders.Abstracts;
using Carcass.Data.Core.EventSourcing.EventStores;
using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Snapshotting.Repositories.Abstracts;
using Carcass.Data.Core.Inbox;
using Carcass.Data.Core.Inbox.Abstracts;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.Data.Core.Tenancy;
using Carcass.Data.Core.Tenancy.Abstracts;
using Microsoft.Extensions.DependencyInjection.Extensions;

// ReSharper disable UnusedMember.Global
// ReSharper disable CheckNamespace

namespace Microsoft.Extensions.DependencyInjection;

// ReSharper disable once UnusedType.Global
/// <summary>
///     Provides extension methods for registering Carcass Event Sourcing services
///     in the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Adds the CapitalizedAggregateNameResolutionStrategy implementation of IAggregateNameResolutionStrategy
    ///     to the specified IServiceCollection. This strategy is used for resolving aggregate names in event sourcing.
    /// </summary>
    /// <param name="services">
    ///     The IServiceCollection to which the CapitalizedAggregateNameResolutionStrategy will be added.
    /// </param>
    /// <returns>
    ///     The same IServiceCollection instance with the CapitalizedAggregateNameResolutionStrategy registered.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when the provided services argument is null.
    /// </exception>
    public static IServiceCollection AddCarcassEventSourcingCapitalizedAggregateNameResolutionStrategy(
        this IServiceCollection services
    )
    {
        ArgumentVerifier.NotNull(services);

        return services.AddSingleton<IAggregateNameResolutionStrategy, CapitalizedAggregateNameResolutionStrategy>();
    }

    /// <summary>
    ///     Adds services related to Carcass event sourcing domain events to the service collection.
    /// </summary>
    /// <param name="services">The service collection to which the services will be added.</param>
    /// <returns>The updated service collection with the domain event services registered.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="services" /> is null.</exception>
    public static IServiceCollection AddCarcassEventSourcingDomainEvents(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services);

        services.TryAddSingleton<IDomainEventTypeRegistry>(serviceProvider =>
            new DomainEventTypeRegistry(serviceProvider.GetServices<DomainEventTypeRegistration>())
        );

        return services
            .AddScoped<IDomainEventUpgraderFactory, DomainEventUpgraderFactory>()
            .AddScoped<IDomainEventUpgraderDispatcher, DomainEventUpgraderDispatcher>();
    }

    /// <summary>
    ///     Registers a domain event type with a stable event name and reflection-based serialization.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="eventName">The stable event name stored in event history.</param>
    /// <param name="schemaVersion">The event schema version.</param>
    /// <returns>The same service collection.</returns>
    [RequiresUnreferencedCode("Reflection-based event serialization is not trimming compatible. Pass explicit serializer and deserializer delegates using JsonSerializerContext.")]
    [RequiresDynamicCode("Reflection-based event serialization is not compatible with Native AOT. Pass explicit serializer and deserializer delegates using JsonSerializerContext.")]
    public static IServiceCollection AddCarcassDomainEvent<TEvent>(
        this IServiceCollection services,
        string eventName,
        int schemaVersion = 1
    ) where TEvent : IDomainEvent
    {
        ArgumentVerifier.NotNull(services);

        services.TryAddSingleton<IDomainEventTypeRegistry>(serviceProvider =>
            new DomainEventTypeRegistry(serviceProvider.GetServices<DomainEventTypeRegistration>())
        );
        services.AddSingleton(DomainEventTypeRegistration.Create<TEvent>(eventName, schemaVersion));

        return services;
    }

    /// <summary>
    ///     Registers a domain event type with a stable event name and explicit typed serialization delegates.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="eventName">The stable event name stored in event history.</param>
    /// <param name="schemaVersion">The event schema version.</param>
    /// <param name="serializer">The typed serializer delegate.</param>
    /// <param name="deserializer">The typed deserializer delegate.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassDomainEvent<TEvent>(
        this IServiceCollection services,
        string eventName,
        int schemaVersion,
        Func<ISerializationProvider, TEvent, string> serializer,
        Func<ISerializationProvider, string, TEvent?> deserializer
    ) where TEvent : IDomainEvent
    {
        ArgumentVerifier.NotNull(services);

        services.TryAddSingleton<IDomainEventTypeRegistry>(serviceProvider =>
            new DomainEventTypeRegistry(serviceProvider.GetServices<DomainEventTypeRegistration>())
        );
        services.AddSingleton(DomainEventTypeRegistration.Create(eventName, schemaVersion, serializer, deserializer));

        return services;
    }

    /// <summary>
    ///     Registers a tenant data options provider backed by a factory.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="optionsFactory">The tenant options factory.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    public static IServiceCollection AddCarcassTenantDataOptionsProvider(
        this IServiceCollection services,
        Func<string, TenantDataOptions?> optionsFactory
    )
    {
        ArgumentVerifier.NotNull(services);
        ArgumentVerifier.NotNull(optionsFactory);

        return services.AddScoped<ITenantDataOptionsProvider>(serviceProvider =>
            new TenantDataOptionsProvider(optionsFactory, serviceProvider.GetService<ITenantIdAccessor>())
        );
    }

    /// <summary>
    ///     Registers the in-memory outbox store.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassInMemoryOutboxStore(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services);

        return services.AddSingleton<IOutboxStore, InMemoryOutboxStore>();
    }

    /// <summary>
    ///     Registers the in-memory inbox store.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassInMemoryInboxStore(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services);

        return services.AddSingleton<IInboxStore, InMemoryInboxStore>();
    }

    /// <summary>
    ///     Registers explicit event-sourcing options.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="options">The event-sourcing options.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEventSourcingOptions(
        this IServiceCollection services,
        EventSourcingOptions options
    )
    {
        ArgumentVerifier.NotNull(services);
        ArgumentVerifier.NotNull(options);

        return services.AddSingleton(options);
    }

    /// <summary>
    ///     Registers the event-sourced aggregate repository.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCarcassEventSourcedAggregateRepository(this IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services);

        services.TryAddSingleton<IDomainEventTypeRegistry>(serviceProvider =>
            new DomainEventTypeRegistry(serviceProvider.GetServices<DomainEventTypeRegistration>())
        );

        return services.AddScoped<IAggregateRepository>(serviceProvider => new EventSourcedAggregateRepository(
                serviceProvider.GetRequiredService<IEventStore>(),
                serviceProvider.GetRequiredService<ISerializationProvider>(),
                serviceProvider.GetRequiredService<IDomainEventTypeRegistry>(),
                serviceProvider.GetService<IDomainEventUpgraderDispatcher>(),
                serviceProvider.GetService<ISnapshotRepository>(),
                serviceProvider.GetService<EventSourcingOptions>(),
                serviceProvider.GetService<TimeProvider>(),
                serviceProvider.GetService<ITenantIdAccessor>(),
                serviceProvider.GetService<IUserIdAccessor>(),
                serviceProvider.GetService<ICorrelationIdAccessor>()
            )
        );
    }
}