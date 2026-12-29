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
using Carcass.Data.Core.Domain.DomainEvents;

namespace Carcass.Data.Core.EventSourcing.DomainEvents.Registry;

/// <summary>
///     Describes a registered domain event type with its stable event name, schema version, and serialization delegates.
/// </summary>
public sealed class DomainEventTypeRegistration
{
    private readonly Func<ISerializationProvider, IDomainEvent, string> _serializer;
    private readonly Func<ISerializationProvider, string, IDomainEvent?> _deserializer;

    /// <summary>
    ///     Creates a domain event registration from explicit serializer delegates.
    /// </summary>
    /// <param name="eventType">The CLR event type.</param>
    /// <param name="eventName">The stable event name stored in event history.</param>
    /// <param name="schemaVersion">The event schema version.</param>
    /// <param name="serializer">The serializer delegate.</param>
    /// <param name="deserializer">The deserializer delegate.</param>
    /// <exception cref="ArgumentException">Thrown when the event type, name, or schema version is invalid.</exception>
    /// <exception cref="ArgumentNullException">Thrown when a required delegate is null.</exception>
    public DomainEventTypeRegistration(
        Type eventType,
        string eventName,
        int schemaVersion,
        Func<ISerializationProvider, IDomainEvent, string> serializer,
        Func<ISerializationProvider, string, IDomainEvent?> deserializer
    )
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentNullException.ThrowIfNull(deserializer);

        if (!typeof(IDomainEvent).IsAssignableFrom(eventType))
            throw new ArgumentException($"Event type '{eventType.FullName}' must implement IDomainEvent.", nameof(eventType));

        if (string.IsNullOrWhiteSpace(eventName))
            throw new ArgumentException("The event name must contain non-white-space characters.", nameof(eventName));

        if (schemaVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(schemaVersion), schemaVersion, "The schema version must be positive.");

        EventType = eventType;
        EventName = eventName;
        SchemaVersion = schemaVersion;
        _serializer = serializer;
        _deserializer = deserializer;
    }

    /// <summary>
    ///     Gets the CLR event type.
    /// </summary>
    public Type EventType { get; }

    /// <summary>
    ///     Gets the stable event name stored in event history.
    /// </summary>
    public string EventName { get; }

    /// <summary>
    ///     Gets the event schema version.
    /// </summary>
    public int SchemaVersion { get; }

    /// <summary>
    ///     Creates a registration that uses reflection-based serialization from the provider.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="eventName">The stable event name stored in event history.</param>
    /// <param name="schemaVersion">The event schema version.</param>
    /// <returns>The domain event registration.</returns>
    [RequiresUnreferencedCode("Reflection-based event serialization is not trimming compatible. Pass explicit serializer and deserializer delegates using JsonSerializerContext.")]
    [RequiresDynamicCode("Reflection-based event serialization is not compatible with Native AOT. Pass explicit serializer and deserializer delegates using JsonSerializerContext.")]
    public static DomainEventTypeRegistration Create<TEvent>(string eventName, int schemaVersion = 1)
        where TEvent : IDomainEvent
    {
        Func<ISerializationProvider, IDomainEvent, string> serialize =
            static (provider, domainEvent) => provider.Serialize((TEvent) domainEvent);
        Func<ISerializationProvider, string, IDomainEvent?> deserialize =
            static (provider, payload) => provider.Deserialize<TEvent>(payload);

        return new DomainEventTypeRegistration(typeof(TEvent), eventName, schemaVersion, serialize, deserialize);
    }

    /// <summary>
    ///     Creates a registration with explicit source-generation-friendly serializer delegates.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="eventName">The stable event name stored in event history.</param>
    /// <param name="schemaVersion">The event schema version.</param>
    /// <param name="serializer">The typed serializer delegate.</param>
    /// <param name="deserializer">The typed deserializer delegate.</param>
    /// <returns>The domain event registration.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a serializer or deserializer delegate is null.</exception>
    public static DomainEventTypeRegistration Create<TEvent>(
        string eventName,
        int schemaVersion,
        Func<ISerializationProvider, TEvent, string> serializer,
        Func<ISerializationProvider, string, TEvent?> deserializer
    ) where TEvent : IDomainEvent
    {
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentNullException.ThrowIfNull(deserializer);

        return new DomainEventTypeRegistration(
            typeof(TEvent),
            eventName,
            schemaVersion,
            (provider, domainEvent) => serializer(provider, (TEvent) domainEvent),
            (provider, payload) => deserializer(provider, payload)
        );
    }

    /// <summary>
    ///     Serializes a domain event through the registration's typed delegate.
    /// </summary>
    /// <param name="serializationProvider">The serialization provider.</param>
    /// <param name="domainEvent">The domain event to serialize.</param>
    /// <returns>The serialized payload.</returns>
    /// <exception cref="ArgumentException">Thrown when the event does not match the registered event type.</exception>
    public string Serialize(ISerializationProvider serializationProvider, IDomainEvent domainEvent)
    {
        ArgumentVerifier.NotNull(serializationProvider);
        ArgumentVerifier.NotNull(domainEvent);

        if (!EventType.IsInstanceOfType(domainEvent))
            throw new ArgumentException(
                $"Domain event '{domainEvent.GetType().FullName}' is not registered as '{EventName}'.",
                nameof(domainEvent)
            );

        return _serializer(serializationProvider, domainEvent);
    }

    /// <summary>
    ///     Deserializes a payload through the registration's typed delegate.
    /// </summary>
    /// <param name="serializationProvider">The serialization provider.</param>
    /// <param name="payload">The serialized payload.</param>
    /// <returns>The deserialized domain event.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the deserializer returns null.</exception>
    public IDomainEvent Deserialize(ISerializationProvider serializationProvider, string payload)
    {
        ArgumentVerifier.NotNull(serializationProvider);
        ArgumentVerifier.NotNull(payload);

        return _deserializer(serializationProvider, payload)
               ?? throw new InvalidOperationException(
                   $"Deserializer for domain event '{EventName}' returned null."
               );
    }
}