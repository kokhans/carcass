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

using System.Collections;
using Carcass.Core;
using Microsoft.Extensions.Logging;

namespace Carcass.Logging.Redaction;

internal sealed class RedactingLogger(ILogger innerLogger, SensitiveDataRedactor redactor) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull =>
        innerLogger.BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => innerLogger.IsEnabled(logLevel);

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    )
    {
        ArgumentVerifier.NotNull(formatter, nameof(formatter));

        if (!redactor.Enabled)
        {
            innerLogger.Log(logLevel, eventId, state, exception, formatter);
            return;
        }

        string message = redactor.Redact(formatter(state, exception));
        if (state is IReadOnlyList<KeyValuePair<string, object?>> values)
        {
            List<KeyValuePair<string, object?>> redactedValues = values
                .Select(entry => new KeyValuePair<string, object?>(entry.Key, redactor.RedactValue(entry.Key, entry.Value)))
                .ToList();
            foreach (KeyValuePair<string, object?> entry in values)
            {
                if (!redactor.IsSensitiveKey(entry.Key) || entry.Value is null)
                    continue;

                string? sensitiveValue = entry.Value.ToString();
                if (!string.IsNullOrEmpty(sensitiveValue))
                    message = message.Replace(sensitiveValue, redactor.RedactValue(entry.Key, sensitiveValue)?.ToString(), StringComparison.Ordinal);
            }

            RedactedLogState redactedState = new(redactedValues, message);
            innerLogger.Log(logLevel, eventId, redactedState, exception, static (current, _) => current.Message);
            return;
        }

        innerLogger.Log(logLevel, eventId, message, exception, static (current, _) => current);
    }

    private sealed class RedactedLogState(
        IReadOnlyList<KeyValuePair<string, object?>> values,
        string message
    ) : IReadOnlyList<KeyValuePair<string, object?>>
    {
        public string Message { get; } = message;

        public int Count => values.Count;

        public KeyValuePair<string, object?> this[int index] => values[index];

        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => values.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

internal sealed class RedactingLogger<T>(ILogger<T> innerLogger, SensitiveDataRedactor redactor) : ILogger<T>
{
    private readonly RedactingLogger _logger = new(innerLogger, redactor);

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => _logger.BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => _logger.IsEnabled(logLevel);

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    ) => _logger.Log(logLevel, eventId, state, exception, formatter);
}