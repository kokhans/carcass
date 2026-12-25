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

using System.ComponentModel.DataAnnotations;
using Carcass.Core;
using Carcass.SignalR.Messages;
using Carcass.SignalR.Validation.Abstracts;

namespace Carcass.SignalR.Validation;

/// <summary>
///     Validates SignalR message envelopes and hub method arguments.
/// </summary>
public sealed class HubMessageValidator : IHubMessageValidator
{
    /// <summary>
    ///     Validates a message envelope.
    /// </summary>
    /// <typeparam name="TPayload">The payload type.</typeparam>
    /// <param name="envelope">The envelope to validate.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="envelope" /> is null.</exception>
    /// <exception cref="ValidationException">Thrown when envelope metadata or payload is invalid.</exception>
    public void ValidateEnvelope<TPayload>(HubMessageEnvelope<TPayload> envelope)
    {
        ArgumentVerifier.NotNull(envelope, nameof(envelope));

        List<ValidationResult> results = [];
        if (envelope.Id == Guid.Empty)
            results.Add(new ValidationResult("Message identifier cannot be empty.", [nameof(envelope.Id)]));
        if (string.IsNullOrWhiteSpace(envelope.Type))
            results.Add(new ValidationResult("Message type cannot be empty.", [nameof(envelope.Type)]));
        if (envelope.Version <= 0)
            results.Add(new ValidationResult("Message version must be positive.", [nameof(envelope.Version)]));
        object? payload = envelope.Payload;
        if (payload is not null)
            Validator.TryValidateObject(payload, new ValidationContext(payload), results, true);

        ThrowIfInvalid(results);
    }

    /// <summary>
    ///     Validates hub method arguments.
    /// </summary>
    /// <param name="arguments">The argument values.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="arguments" /> is null.</exception>
    /// <exception cref="ValidationException">Thrown when an argument is invalid.</exception>
    public void ValidateArguments(IReadOnlyCollection<object?> arguments)
    {
        ArgumentVerifier.NotNull(arguments, nameof(arguments));

        List<ValidationResult> results = [];
        foreach (object? argument in arguments)
        {
            if (argument is string text && string.IsNullOrWhiteSpace(text))
                results.Add(new ValidationResult("Argument cannot be blank.", ["argument"]));
            else if (argument is not null && argument is not string &&
                     argument.GetType().IsClass &&
                     argument.GetType() != typeof(object))
                Validator.TryValidateObject(argument, new ValidationContext(argument), results, true);
        }

        ThrowIfInvalid(results);
    }

    private static void ThrowIfInvalid(List<ValidationResult> results)
    {
        if (results.Count > 0)
            throw new ValidationException(string.Join(" ", results.Select(result => result.ErrorMessage)));
    }
}