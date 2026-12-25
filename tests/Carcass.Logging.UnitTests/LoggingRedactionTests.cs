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

using System.Diagnostics;
using Carcass.Core.Accessors.CorrelationId.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Logging.Adapters;
using Carcass.Logging.Enrichment;
using Carcass.Logging.Options;
using Carcass.Logging.Redaction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Logging.UnitTests;

public sealed class LoggingRedactionTests
{
    [Fact]
    public void GivenSensitiveMessage_WhenRedacted_ThenShouldRemoveSecrets()
    {
        // Arrange
        SensitiveDataRedactor redactor = new();

        // Act
        string redacted = redactor.Redact(
            "Authorization: Bearer abc.def-123 password=secret token:value api_key=key123"
        );

        // Assert
        redacted.ShouldNotContain("abc.def-123");
        redacted.ShouldNotContain("secret");
        redacted.ShouldNotContain("value");
        redacted.ShouldNotContain("key123");
        redacted.ShouldContain("[REDACTED]");
        redactor.IsSensitiveKey("api-key").ShouldBeTrue();
        redactor.IsSensitiveKey("Password").ShouldBeTrue();
        redactor.IsSensitiveKey("name").ShouldBeFalse();
        redactor.RedactValue("password", "secret").ShouldBe("[REDACTED]");
        redactor.RedactValue("name", "bob").ShouldBe("bob");
    }

    [Fact]
    public void GivenDisabledRedaction_WhenRedacted_ThenShouldKeepOriginalValues()
    {
        // Arrange
        SensitiveDataRedactor redactor = new(new LoggingRedactionOptions
        {
            Enabled = false
        });

        // Act & Assert
        redactor.Redact("password=secret").ShouldBe("password=secret");
        redactor.RedactValue("password", "secret").ShouldBe("secret");
    }

    [Fact]
    public void GivenLoggerAdapterFactory_WhenLoggingStructuredMessage_ThenShouldRedactMessageAndValues()
    {
        // Arrange
        CapturingLoggerFactory loggerFactory = new();
        LoggerAdapterFactory adapterFactory = new(loggerFactory, new LoggingRedactionOptions());
        LoggerAdapter adapter = adapterFactory.CreateLoggerAdapter("tests");

        // Act
        adapter.LogInformation("User {User} logged in with {Password}", "bob", "secret-password");

        // Assert
        loggerFactory.Logger.Messages.Count.ShouldBe(1);
        string message = loggerFactory.Logger.Messages[0];
        message.ShouldContain("bob");
        message.ShouldNotContain("secret-password");
        message.ShouldContain("[REDACTED]");
        KeyValuePair<string, object?> passwordValue = loggerFactory.Logger.Values[0]
            .Single(pair => pair.Key == "Password");
        passwordValue.Value.ShouldBe("[REDACTED]");
    }

    [Fact]
    public void GivenAmbientContext_WhenEnricherCreatesScope_ThenShouldIncludeSafeIdentifiers()
    {
        // Arrange
        CapturingLogger logger = new();
        LoggingScopeEnricher enricher = new(
            new Testing.StaticCorrelationIdAccessor("correlation-1"),
            new Testing.StaticTenantIdAccessor("tenant-1"),
            new Testing.StaticUserIdAccessor("user-1")
        );

        // Act
        IReadOnlyDictionary<string, object?> state = enricher.CreateScopeState();
        using IDisposable? scope = enricher.BeginScope(logger);

        // Assert
        state["correlationId"].ShouldBe("correlation-1");
        state["tenantId"].ShouldBe("tenant-1");
        state["userId"].ShouldBe("user-1");
        scope.ShouldNotBeNull();
        logger.ScopeStates.Single().ShouldBeOfType<Dictionary<string, object?>>()["tenantId"].ShouldBe("tenant-1");
    }

    [Fact]
    public void GivenActiveActivity_WhenEnricherCreatesScope_ThenShouldIncludeTraceId()
    {
        // Arrange
        using Activity activity = new("test-operation");
        activity.Start();
        LoggingScopeEnricher enricher = new(
            new Testing.StaticCorrelationIdAccessor("correlation-1"),
            new Testing.StaticTenantIdAccessor("tenant-1"),
            new Testing.StaticUserIdAccessor("user-1")
        );

        // Act
        IReadOnlyDictionary<string, object?> state = enricher.CreateScopeState();

        // Assert
        state["traceId"].ShouldBe(activity.TraceId.ToString());
        state["correlationId"].ShouldBe("correlation-1");
        state["tenantId"].ShouldBe("tenant-1");
        state["userId"].ShouldBe("user-1");
    }

    [Fact]
    public void GivenLoggingRegistration_WhenScopeResolved_ThenShouldResolveEnricherAndOptions()
    {
        // Arrange
        CapturingLoggerFactory loggerFactory = new();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<ILoggerFactory>(loggerFactory);
        services.AddSingleton<ICorrelationIdAccessor>(new Testing.StaticCorrelationIdAccessor("correlation-1"));
        services.AddSingleton<ITenantIdAccessor>(new Testing.StaticTenantIdAccessor("tenant-1"));
        services.AddSingleton<IUserIdAccessor>(new Testing.StaticUserIdAccessor("user-1"));

        // Act
        services.AddCarcassLoggerAdapterFactory(options => options.Replacement = "***");
        using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);
        using IServiceScope scope = provider.CreateScope();
        LoggingScopeEnricher enricher = scope.ServiceProvider.GetRequiredService<LoggingScopeEnricher>();
        LoggingRedactionOptions options = provider.GetRequiredService<LoggingRedactionOptions>();

        // Assert
        options.Replacement.ShouldBe("***");
        enricher.CreateScopeState()["tenantId"].ShouldBe("tenant-1");
        services.Single(descriptor => descriptor.ServiceType == typeof(LoggingScopeEnricher))
            .Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    private sealed class CapturingLoggerFactory : ILoggerFactory
    {
        public CapturingLogger Logger { get; } = new();

        public void AddProvider(ILoggerProvider provider)
        {
        }

        public ILogger CreateLogger(string categoryName) => Logger;

        public void Dispose()
        {
        }
    }

    private sealed class CapturingLogger : ILogger
    {
        public List<string> Messages { get; } = [];

        public List<IReadOnlyList<KeyValuePair<string, object?>>> Values { get; } = [];

        public List<object?> ScopeStates { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            ScopeStates.Add(state);
            return new ScopeDisposable();
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            Messages.Add(formatter(state, exception));
            if (state is IEnumerable<KeyValuePair<string, object?>> values)
                Values.Add(values.ToArray());
        }
    }

    private sealed class ScopeDisposable : IDisposable
    {
        public void Dispose()
        {
        }
    }
}