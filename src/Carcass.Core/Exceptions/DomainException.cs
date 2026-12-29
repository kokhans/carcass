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

using System.Collections.ObjectModel;

namespace Carcass.Core.Exceptions;

/// <summary>
///     Describes the HTTP-relevant category of a domain failure.
/// </summary>
public enum DomainFailureKind
{
    /// <summary>
    ///     A request validation failure maps to HTTP 400.
    /// </summary>
    Validation,

    /// <summary>
    ///     A domain rule violation maps to HTTP 422.
    /// </summary>
    RuleViolation,

    /// <summary>
    ///     A missing domain resource maps to HTTP 404.
    /// </summary>
    NotFound,

    /// <summary>
    ///     A domain state conflict maps to HTTP 409.
    /// </summary>
    Conflict,

    /// <summary>
    ///     A forbidden domain operation maps to HTTP 403.
    /// </summary>
    Forbidden
}

/// <summary>
///     Represents a predictable domain failure with a stable code and optional validation errors.
/// </summary>
public class DomainException : Exception
{
    /// <summary>
    ///     Creates a domain failure.
    /// </summary>
    /// <param name="message">The caller-safe failure message.</param>
    /// <param name="code">The stable domain failure code.</param>
    /// <param name="kind">The failure category.</param>
    /// <param name="errors">Optional validation errors keyed by member name.</param>
    /// <param name="innerException">The optional inner exception.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="code" /> is empty.</exception>
    public DomainException(
        string message,
        string code,
        DomainFailureKind kind = DomainFailureKind.RuleViolation,
        IReadOnlyDictionary<string, string[]>? errors = null,
        Exception? innerException = null
    ) : base(message, innerException)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("The domain failure code cannot be empty.", nameof(code));

        Code = code;
        Kind = kind;
        Errors = errors is null
            ? null
            : new ReadOnlyDictionary<string, string[]>(
                errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase
                )
            );
    }

    /// <summary>
    ///     Gets the stable domain failure code.
    /// </summary>
    public string Code { get; }

    /// <summary>
    ///     Gets the domain failure category.
    /// </summary>
    public DomainFailureKind Kind { get; }

    /// <summary>
    ///     Gets optional validation errors keyed by member name.
    /// </summary>
    public IReadOnlyDictionary<string, string[]>? Errors { get; }
}