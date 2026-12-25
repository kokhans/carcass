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

using System.Reflection;
using System.Text.Json;
using Carcass.Core;
using Carcass.Core.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.SignalR.Connections.Abstracts;
using Carcass.SignalR.Metrics;
using Carcass.SignalR.Options;
using Carcass.SignalR.Outbox.Abstracts;
using Carcass.SignalR.Publishers;
using Carcass.SignalR.Publishers.Abstracts;
using Carcass.SignalR.Validation.Abstracts;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Carcass.SignalR.Outbox;

/// <summary>
///     Dispatches SignalR publications stored in the outbox.
/// </summary>
public sealed class HubOutboxDispatcher : IHubOutboxDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ISerializationProvider _serializationProvider;
    private readonly IHubMetrics? _metrics;
    private readonly CarcassSignalROptions _options;

    /// <summary>
    ///     Creates a SignalR outbox dispatcher.
    /// </summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <param name="serializationProvider">The serialization provider.</param>
    /// <param name="metrics">The optional SignalR metrics.</param>
    /// <param name="options">The optional SignalR options.</param>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
    public HubOutboxDispatcher(
        IServiceProvider serviceProvider,
        ISerializationProvider serializationProvider,
        IHubMetrics? metrics = null,
        CarcassSignalROptions? options = null
    )
    {
        ArgumentVerifier.NotNull(serviceProvider, nameof(serviceProvider));
        ArgumentVerifier.NotNull(serializationProvider, nameof(serializationProvider));

        _serviceProvider = serviceProvider;
        _serializationProvider = serializationProvider;
        _metrics = metrics;
        _options = options ?? new CarcassSignalROptions();
    }

    /// <summary>
    ///     Dispatches an outbox message.
    /// </summary>
    /// <param name="message">The outbox message.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task DispatchAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(message, nameof(message));

        if (!string.Equals(message.Type, "Carcass.SignalR", StringComparison.Ordinal))
            throw new InvalidOperationException($"Unsupported outbox message type '{message.Type}'.");

        HubOutboxCommand command = _serializationProvider.Deserialize<HubOutboxCommand>(message.Payload);
        Type hubType = Type.GetType(command.HubTypeName)
                       ?? throw new InvalidOperationException($"Hub type '{command.HubTypeName}' could not be resolved.");
        if (!typeof(Hub).IsAssignableFrom(hubType))
            throw new InvalidOperationException($"Type '{command.HubTypeName}' is not a SignalR hub.");

        if (_options.EnableMetrics && message.Attempts > 0)
            _metrics?.RecordRetry(hubType.Name);

        Type publisherType = typeof(HubPublisher<>).MakeGenericType(hubType);
        ConstructorInfo? constructor = publisherType.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(candidate => candidate.GetParameters().Length == 9);
        if (constructor is null)
            throw new InvalidOperationException($"HubPublisher<{hubType.Name}> constructor could not be resolved.");

        Type hubContextType = typeof(IHubContext<>).MakeGenericType(hubType);
        object hubContext = _serviceProvider.GetRequiredService(hubContextType);
        object? publisher = constructor.Invoke(
            [
                hubContext,
                _serviceProvider.GetService<IHubConnectionTracker>(),
                _metrics,
                _serviceProvider.GetService<ITenantIdAccessor>(),
                _serviceProvider.GetService<IHubMessageValidator>(),
                _serviceProvider.GetService<IOutboxStore>(),
                _serializationProvider,
                _serviceProvider.GetService<TimeProvider>(),
                _options
            ]
        );

        try
        {
            await ((IHubPublisherBase) publisher).PublishEnvelopeAsync(
                command.Envelope,
                command.ToTarget(),
                cancellationToken
            );
        }
        catch (Exception exception)
        {
            if (_options.EnableMetrics)
                _metrics?.RecordError(hubType.Name, exception.GetType().Name);
            throw;
        }
    }
}