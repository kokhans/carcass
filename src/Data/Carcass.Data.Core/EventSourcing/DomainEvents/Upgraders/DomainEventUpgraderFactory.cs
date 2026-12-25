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
using Carcass.Core.Dependencies;
using Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders.Abstracts;
using Microsoft.Extensions.DependencyInjection;

namespace Carcass.Data.Core.EventSourcing.DomainEvents.Upgraders;

/// <summary>
///     Resolves registered domain event upgraders from the current service provider.
/// </summary>
public sealed class DomainEventUpgraderFactory : IDomainEventUpgraderFactory
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    ///     Creates a domain event upgrader factory.
    /// </summary>
    /// <param name="serviceProvider">The current service provider.</param>
    public DomainEventUpgraderFactory(IServiceProvider serviceProvider)
    {
        ArgumentVerifier.NotNull(serviceProvider);

        _serviceProvider = serviceProvider;
    }

    /// <summary>
    ///     Retrieves an instance of <see cref="IDomainEventUpgrader" /> for the specified domain event type, if available.
    /// </summary>
    /// <param name="domainEventType">The type of the domain event for which the upgrader is to be retrieved.</param>
    /// <returns>
    ///     An instance of <see cref="IDomainEventUpgrader" /> if an upgrader for the specified domain event type is available;
    ///     otherwise, null.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="domainEventType" /> is null.</exception>
    public IDomainEventUpgrader? GetDomainEventUpgrader(Type domainEventType)
    {
        ArgumentVerifier.NotNull(domainEventType);

        if (string.IsNullOrWhiteSpace(domainEventType.FullName))
            return null;

        DependencyStore<Type>? dependencyStore = _serviceProvider.GetService<DependencyStore<Type>>();
        Type? eventUpgraderType = dependencyStore?.GetOptionalDependency(domainEventType.FullName);
        if (eventUpgraderType is null)
            return null;

        if (_serviceProvider.GetService(eventUpgraderType) is IDomainEventUpgrader domainEventUpgrader)
            return domainEventUpgrader;

        throw new InvalidOperationException(
            $"Registered upgrader type '{eventUpgraderType.FullName}' does not implement IDomainEventUpgrader."
        );
    }
}