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

using System.Text.RegularExpressions;
using Carcass.Core;
using Carcass.Logging.Options;

namespace Carcass.Logging.Redaction;

/// <summary>
///     Removes sensitive values from log messages and structured fields.
/// </summary>
public sealed partial class SensitiveDataRedactor
{
    private readonly LoggingRedactionOptions _options;

    /// <summary>
    ///     Creates a redactor with the specified options.
    /// </summary>
    /// <param name="options">The redaction options.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options" /> is null.</exception>
    public SensitiveDataRedactor(LoggingRedactionOptions options)
    {
        ArgumentVerifier.NotNull(options, nameof(options));

        _options = options;
    }

    /// <summary>
    ///     Creates a redactor with default options.
    /// </summary>
    public SensitiveDataRedactor() : this(new LoggingRedactionOptions())
    {
    }

    /// <summary>
    ///     Gets a value indicating whether redaction is enabled.
    /// </summary>
    public bool Enabled => _options.Enabled;

    /// <summary>
    ///     Determines whether a field name is sensitive.
    /// </summary>
    /// <param name="key">The field name.</param>
    /// <returns><c>true</c> when the field is sensitive.</returns>
    public bool IsSensitiveKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        string normalized = key.Replace("-", "_", StringComparison.Ordinal).ToLowerInvariant();
        return _options.SensitiveKeys.Any(sensitive =>
            string.Equals(sensitive.Replace("-", "_", StringComparison.Ordinal).ToLowerInvariant(), normalized, StringComparison.Ordinal)
        );
    }

    /// <summary>
    ///     Redacts a field value when its name is sensitive.
    /// </summary>
    /// <param name="key">The field name.</param>
    /// <param name="value">The field value.</param>
    /// <returns>The redacted value.</returns>
    public object? RedactValue(string? key, object? value)
    {
        if (!_options.Enabled)
            return value;

        return IsSensitiveKey(key) ? _options.Replacement : value;
    }

    /// <summary>
    ///     Redacts credentials and secrets from a message.
    /// </summary>
    /// <param name="message">The message to redact.</param>
    /// <returns>The redacted message.</returns>
    public string Redact(string? message)
    {
        if (!_options.Enabled || string.IsNullOrEmpty(message))
            return message ?? string.Empty;

        string redacted = BearerPattern().Replace(message, $"Bearer {_options.Replacement}");
        return SensitivePattern().Replace(redacted, match =>
            $"{match.Groups[1].Value}={_options.Replacement}"
        );
    }

    [GeneratedRegex(@"\bBearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
    private static partial Regex BearerPattern();

    [GeneratedRegex(
        @"(?i)\b(password|passwd|pwd|secret|token|access[_-]?token|refresh[_-]?token|api[_-]?key|authorization|client[_-]?secret)\s*[:=]\s*([^\s,;]+)"
    )]
    private static partial Regex SensitivePattern();
}