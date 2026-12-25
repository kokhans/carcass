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

namespace Carcass.Data.Core.EventSourcing.DomainEvents.Registry;

/// <summary>
///     Resolves domain event registrations by stable event name or CLR type.
/// </summary>
public interface IDomainEventTypeRegistry
{
    /// <summary>
    ///     Gets all registered domain event types.
    /// </summary>
    IReadOnlyCollection<DomainEventTypeRegistration> Registrations { get; }

    /// <summary>
    ///     Gets the registration for a stable event name.
    /// </summary>
    /// <param name="eventName">The stable event name.</param>
    /// <returns>The matching registration.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the event name is not registered.</exception>
    DomainEventTypeRegistration GetRegistration(string eventName);

    /// <summary>
    ///     Gets the registration for a CLR event type.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <returns>The matching registration.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the event type is not registered.</exception>
    DomainEventTypeRegistration GetRegistration(Type eventType);

    /// <summary>
    ///     Attempts to get a registration by stable event name.
    /// </summary>
    /// <param name="eventName">The stable event name.</param>
    /// <param name="registration">The matching registration when found.</param>
    /// <returns><c>true</c> when the registration exists; otherwise, <c>false</c>.</returns>
    bool TryGetRegistration(string eventName, out DomainEventTypeRegistration? registration);

    /// <summary>
    ///     Attempts to get a registration by CLR event type.
    /// </summary>
    /// <param name="eventType">The event type.</param>
    /// <param name="registration">The matching registration when found.</param>
    /// <returns><c>true</c> when the registration exists; otherwise, <c>false</c>.</returns>
    bool TryGetRegistration(Type eventType, out DomainEventTypeRegistration? registration);
}