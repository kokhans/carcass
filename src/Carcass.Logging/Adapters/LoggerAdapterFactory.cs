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
using Carcass.Logging.Adapters.Abstracts;
using Carcass.Logging.Options;
using Carcass.Logging.Redaction;
using Microsoft.Extensions.Logging;

namespace Carcass.Logging.Adapters;

/// <summary>
///     Provides functionality to create logger adapter instances by utilizing a logger factory.
/// </summary>
public sealed class LoggerAdapterFactory : ILoggerAdapterFactory
{
    /// <summary>
    ///     The logger factory used to create logger instances for adapter categories.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    ///     Thrown if the <c>ILoggerFactory</c> instance is not provided during initialization.
    /// </exception>
    private readonly ILoggerFactory _loggerFactory;

    /// <summary>
    ///     Redacts sensitive values in log messages and structured fields.
    /// </summary>
    private readonly SensitiveDataRedactor _redactor;

    /// <summary>
    ///     Responsible for creating instances of logger adapters for specified category names.
    /// </summary>
    public LoggerAdapterFactory(ILoggerFactory loggerFactory) : this(loggerFactory, new LoggingRedactionOptions())
    {
    }

    /// <summary>
    ///     Responsible for creating instances of logger adapters with redaction options.
    /// </summary>
    /// <param name="loggerFactory">The logger factory.</param>
    /// <param name="redactionOptions">The redaction options.</param>
    public LoggerAdapterFactory(ILoggerFactory loggerFactory, LoggingRedactionOptions redactionOptions)
    {
        ArgumentVerifier.NotNull(loggerFactory, nameof(loggerFactory));
        ArgumentVerifier.NotNull(redactionOptions, nameof(redactionOptions));

        _loggerFactory = loggerFactory;
        _redactor = new SensitiveDataRedactor(redactionOptions);
    }

    /// <summary>
    ///     Creates an instance of a logger adapter for the specified category type.
    /// </summary>
    /// <typeparam name="TCategoryName">The type used to define the logging category.</typeparam>
    /// <returns>A logger adapter instance specific to the provided category type.</returns>
    public LoggerAdapter<TCategoryName> CreateLoggerAdapter<TCategoryName>()
    {
        ILogger<TCategoryName> logger = _loggerFactory.CreateLogger<TCategoryName>();
        ILogger<TCategoryName> redactingLogger = new RedactingLogger<TCategoryName>(logger, _redactor);

        return new LoggerAdapter<TCategoryName>(redactingLogger);
    }

    /// <summary>
    ///     Creates an instance of a logger adapter using the provided logger.
    /// </summary>
    /// <param name="logger">
    ///     The logger instance to be wrapped by the logger adapter.
    /// </param>
    /// <returns>
    ///     A new instance of <see cref="LoggerAdapter" /> that wraps the specified logger.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when the provided <paramref name="logger" /> is null.
    /// </exception>
    public LoggerAdapter CreateLoggerAdapter(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        return new LoggerAdapter(new RedactingLogger(logger, _redactor));
    }

    /// <summary>
    ///     Creates a logger adapter instance for the specified category name.
    /// </summary>
    /// <param name="categoryName">
    ///     The name of the category for which the logger adapter should be created.
    /// </param>
    /// <returns>
    ///     A new instance of <see cref="LoggerAdapter" /> initialized with the specified category name.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when the <paramref name="categoryName" /> is <c>null</c>.
    /// </exception>
    public LoggerAdapter CreateLoggerAdapter(string categoryName)
    {
        ArgumentNullException.ThrowIfNull(categoryName);

        ILogger logger = _loggerFactory.CreateLogger(categoryName);
        return new LoggerAdapter(new RedactingLogger(logger, _redactor));
    }
}