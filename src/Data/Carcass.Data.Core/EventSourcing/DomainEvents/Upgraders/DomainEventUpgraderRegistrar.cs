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
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders.Abstracts;
using Microsoft.Extensions.DependencyInjection;

// ReSharper disable UnusedMember.Global

namespace Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders;

// ReSharper disable once UnusedType.Global
/// <summary>
///     Facilitates the registration and management of domain event upgraders, ensuring that
///     the appropriate upgrader implementations can be resolved and utilized within an
///     event-sourced system.
/// </summary>
public sealed class DomainEventUpgraderRegistrar
{
    /// <summary>
    ///     Stores domain event upgrader registrations keyed by the associated domain event type.
    /// </summary>
    private readonly List<(Type DomainEventType, Type UpgraderType)> _registrations = [];

    /// <summary>
    ///     Registers an upgrader for a specific domain event type to facilitate its transformation
    ///     during event sourcing updates.
    /// </summary>
    /// <typeparam name="TDomainEvent">The type of the domain event being upgraded.</typeparam>
    /// <typeparam name="TDomainEventUpgrader">
    ///     The type of the upgrader that implements <see cref="IDomainEventUpgrader" /> for the specified
    ///     domain event type.
    /// </typeparam>
    /// <returns>
    ///     Returns the current instance of <see cref="DomainEventUpgraderRegistrar" /> for method chaining.
    /// </returns>
    public DomainEventUpgraderRegistrar AddDomainEventUpgrader<TDomainEvent, TDomainEventUpgrader>()
        where TDomainEvent : IDomainEvent
        where TDomainEventUpgrader : class, IDomainEventUpgrader
    {
        _registrations.Add((typeof(TDomainEvent), typeof(TDomainEventUpgrader)));

        return this;
    }

    /// <summary>
    ///     Registers domain event upgraders as keyed <see cref="IDomainEventUpgrader" /> services keyed by domain event type.
    /// </summary>
    /// <param name="services">The service collection to register the upgraders into.</param>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="services" /> parameter is null.</exception>
    public void Register(IServiceCollection services)
    {
        ArgumentVerifier.NotNull(services);

        foreach ((Type domainEventType, Type upgraderType) in _registrations)
        {
            services.AddKeyedSingleton(
                typeof(IDomainEventUpgrader),
                domainEventType,
                upgraderType
            );
        }
    }
}