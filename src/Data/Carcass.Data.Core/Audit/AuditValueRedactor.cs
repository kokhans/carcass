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

namespace Carcass.Data.Core.Audit;

/// <summary>
///     Redacts sensitive property values before they are stored in audit entries.
/// </summary>
public sealed class AuditValueRedactor(AuditRedactionOptions options)
{
    /// <summary>
    ///     Creates a redactor with default options.
    /// </summary>
    public AuditValueRedactor() : this(new AuditRedactionOptions())
    {
    }

    /// <summary>
    ///     Gets the redaction options.
    /// </summary>
    public AuditRedactionOptions Options { get; } = options ?? throw new ArgumentNullException(nameof(options));

    /// <summary>
    ///     Determines whether a property name is sensitive.
    /// </summary>
    /// <param name="propertyName">The property name.</param>
    /// <returns><c>true</c> when the property is sensitive.</returns>
    public bool IsSensitive(string propertyName)
    {
        ArgumentVerifier.NotNull(propertyName, nameof(propertyName));

        return Options.Enabled && Options.SensitivePropertyNames.Any(pattern =>
            propertyName.Contains(pattern, StringComparison.OrdinalIgnoreCase)
        );
    }

    /// <summary>
    ///     Redacts a value when the property name is sensitive.
    /// </summary>
    /// <param name="propertyName">The property name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The redacted value.</returns>
    public object? Redact(string propertyName, object? value)
    {
        if (!Options.Enabled || value is null || !IsSensitive(propertyName))
            return value;

        return Options.Replacement;
    }
}