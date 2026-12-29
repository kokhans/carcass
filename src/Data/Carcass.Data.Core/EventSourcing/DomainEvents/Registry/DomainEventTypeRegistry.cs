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
using Carcass.Core.Serialization.Abstracts;
using Carcass.Data.Core.Domain.DomainEvents;

namespace Carcass.Data.Core.EventSourcing.DomainEvents.Registry;

/// <summary>
///     Stores explicit domain event registrations with stable event names.
/// </summary>
public sealed class DomainEventTypeRegistry : IDomainEventTypeRegistry
{
    private readonly object _gate = new();
    private readonly Dictionary<string, DomainEventTypeRegistration> _registrationsByName = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, DomainEventTypeRegistration> _registrationsByType = [];

    /// <summary>
    ///     Creates an empty domain event type registry.
    /// </summary>
    public DomainEventTypeRegistry()
    {
    }

    /// <summary>
    ///     Creates a domain event type registry from existing registrations.
    /// </summary>
    /// <param name="registrations">The registrations to include.</param>
    public DomainEventTypeRegistry(IEnumerable<DomainEventTypeRegistration> registrations)
    {
        ArgumentNullException.ThrowIfNull(registrations);

        foreach (DomainEventTypeRegistration registration in registrations)
            Register(registration);
    }

    /// <summary>
    ///     Gets all registered domain event types.
    /// </summary>
    public IReadOnlyCollection<DomainEventTypeRegistration> Registrations
    {
        get
        {
            lock (_gate)
                return _registrationsByType.Values.ToArray();
        }
    }

    /// <summary>
    ///     Registers a domain event type with a stable event name and reflection-based serialization.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="eventName">The stable event name stored in event history.</param>
    /// <param name="schemaVersion">The event schema version.</param>
    /// <returns>The current registry.</returns>
    [RequiresUnreferencedCode("Reflection-based event serialization is not trimming compatible. Pass explicit serializer and deserializer delegates using JsonSerializerContext.")]
    [RequiresDynamicCode("Reflection-based event serialization is not compatible with Native AOT. Pass explicit serializer and deserializer delegates using JsonSerializerContext.")]
    public DomainEventTypeRegistry Register<TEvent>(string eventName, int schemaVersion = 1)
        where TEvent : IDomainEvent
    {
        Register(DomainEventTypeRegistration.Create<TEvent>(eventName, schemaVersion));

        return this;
    }

    /// <summary>
    ///     Registers a domain event type with a stable event name and explicit typed serialization delegates.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="eventName">The stable event name stored in event history.</param>
    /// <param name="schemaVersion">The event schema version.</param>
    /// <param name="serializer">The typed serializer delegate.</param>
    /// <param name="deserializer">The typed deserializer delegate.</param>
    /// <returns>The current registry.</returns>
    public DomainEventTypeRegistry Register<TEvent>(
        string eventName,
        int schemaVersion,
        Func<ISerializationProvider, TEvent, string> serializer,
        Func<ISerializationProvider, string, TEvent?> deserializer
    ) where TEvent : IDomainEvent
    {
        Register(DomainEventTypeRegistration.Create(eventName, schemaVersion, serializer, deserializer));

        return this;
    }

    /// <summary>
    ///     Registers a domain event type registration.
    /// </summary>
    /// <param name="registration">The registration to add.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="registration" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the event name or CLR type is already registered.</exception>
    public void Register(DomainEventTypeRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);

        lock (_gate)
        {
            if (_registrationsByName.TryGetValue(registration.EventName, out DomainEventTypeRegistration? existingByName))
                throw new InvalidOperationException(
                    $"Domain event name '{registration.EventName}' is already registered for type '{existingByName.EventType.FullName}'."
                );

            if (_registrationsByType.TryGetValue(registration.EventType, out DomainEventTypeRegistration? existingByType))
                throw new InvalidOperationException(
                    $"Domain event type '{registration.EventType.FullName}' is already registered as '{existingByType.EventName}'."
                );

            _registrationsByName.Add(registration.EventName, registration);
            _registrationsByType.Add(registration.EventType, registration);
        }
    }

    /// <summary>
    ///     Gets the registration for a stable event name.
    /// </summary>
    /// <param name="eventName">The stable event name.</param>
    /// <returns>The matching registration.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the event name is not registered.</exception>
    public DomainEventTypeRegistration GetRegistration(string eventName)
    {
        ArgumentNullException.ThrowIfNull(eventName);

        lock (_gate)
        {
            if (_registrationsByName.TryGetValue(eventName, out DomainEventTypeRegistration? registration))
                return registration;
        }

        throw new InvalidOperationException($"Domain event '{eventName}' is not registered.");
    }

    /// <summary>
    ///     Gets the registration for a CLR event type.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <returns>The matching registration.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the event type is not registered.</exception>
    public DomainEventTypeRegistration GetRegistration(Type eventType)
    {
        ArgumentNullException.ThrowIfNull(eventType);

        lock (_gate)
        {
            if (_registrationsByType.TryGetValue(eventType, out DomainEventTypeRegistration? registration))
                return registration;
        }

        throw new InvalidOperationException($"Domain event type '{eventType.FullName}' is not registered.");
    }

    /// <summary>
    ///     Attempts to get a registration by stable event name.
    /// </summary>
    /// <param name="eventName">The stable event name.</param>
    /// <param name="registration">The matching registration when found.</param>
    /// <returns><c>true</c> when the registration exists; otherwise, <c>false</c>.</returns>
    public bool TryGetRegistration(string eventName, out DomainEventTypeRegistration? registration)
    {
        ArgumentNullException.ThrowIfNull(eventName);

        lock (_gate)
            return _registrationsByName.TryGetValue(eventName, out registration);
    }

    /// <summary>
    ///     Attempts to get a registration by CLR event type.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <param name="registration">The matching registration when found.</param>
    /// <returns><c>true</c> when the registration exists; otherwise, <c>false</c>.</returns>
    public bool TryGetRegistration(Type eventType, out DomainEventTypeRegistration? registration)
    {
        ArgumentNullException.ThrowIfNull(eventType);

        lock (_gate)
            return _registrationsByType.TryGetValue(eventType, out registration);
    }
}