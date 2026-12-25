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

using System.Text.Json;
using Carcass.Core;
using Carcass.Core.Abstracts;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.SignalR.Connections;
using Carcass.SignalR.Connections.Abstracts;
using Carcass.SignalR.Messages;
using Carcass.SignalR.Metrics;
using Carcass.SignalR.Options;
using Carcass.SignalR.Outbox;
using Carcass.SignalR.Publishers.Abstracts;
using Carcass.SignalR.Targeting;
using Carcass.SignalR.Validation;
using Carcass.SignalR.Validation.Abstracts;
using Microsoft.AspNetCore.SignalR;

namespace Carcass.SignalR.Publishers;

/// <summary>
///     Publishes tenant-scoped message envelopes to a SignalR hub.
/// </summary>
/// <typeparam name="THub">The hub type.</typeparam>
public sealed class HubPublisher<THub> : IHubPublisher<THub>, IHubPublisherBase where THub : Hub
{
    private readonly IHubContext<THub> _hubContext;
    private readonly IHubConnectionTracker? _connectionTracker;
    private readonly IHubMetrics? _metrics;
    private readonly ITenantIdAccessor? _tenantIdAccessor;
    private readonly IHubMessageValidator _validator;
    private readonly IOutboxStore? _outboxStore;
    private readonly ISerializationProvider? _serializationProvider;
    private readonly TimeProvider _timeProvider;
    private readonly CarcassSignalROptions _options;

    /// <summary>
    ///     Creates a SignalR hub publisher.
    /// </summary>
    /// <param name="hubContext">The hub context.</param>
    /// <param name="connectionTracker">The optional connection tracker.</param>
    /// <param name="metrics">The optional metrics recorder.</param>
    /// <param name="tenantIdAccessor">The optional ambient tenant identifier accessor.</param>
    /// <param name="validator">The optional message validator.</param>
    /// <param name="outboxStore">The optional outbox store.</param>
    /// <param name="serializationProvider">The optional serialization provider.</param>
    /// <param name="timeProvider">The optional time provider.</param>
    /// <param name="options">The optional SignalR options.</param>
    public HubPublisher(
        IHubContext<THub> hubContext,
        IHubConnectionTracker? connectionTracker = null,
        IHubMetrics? metrics = null,
        ITenantIdAccessor? tenantIdAccessor = null,
        IHubMessageValidator? validator = null,
        IOutboxStore? outboxStore = null,
        ISerializationProvider? serializationProvider = null,
        TimeProvider? timeProvider = null,
        CarcassSignalROptions? options = null
    )
    {
        ArgumentVerifier.NotNull(hubContext, nameof(hubContext));

        _hubContext = hubContext;
        _connectionTracker = connectionTracker;
        _metrics = metrics;
        _tenantIdAccessor = tenantIdAccessor;
        _validator = validator ?? new HubMessageValidator();
        _outboxStore = outboxStore;
        _serializationProvider = serializationProvider;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _options = options ?? new CarcassSignalROptions();
    }

    /// <summary>
    ///     Gets the hub type.
    /// </summary>
    public Type HubType => typeof(THub);

    /// <summary>
    ///     Publishes a message envelope to the target.
    /// </summary>
    /// <typeparam name="TPayload">The payload type.</typeparam>
    /// <param name="envelope">The message envelope.</param>
    /// <param name="target">The optional target.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task PublishAsync<TPayload>(
        HubMessageEnvelope<TPayload> envelope,
        HubTarget? target = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(envelope, nameof(envelope));

        _validator.ValidateEnvelope(envelope);
        HubTarget resolvedTarget = target ?? HubTarget.All();
        string tenantId = ResolveTenantId(envelope.TenantId);
        await SendAsync(envelope, resolvedTarget, tenantId, cancellationToken);
    }

    /// <summary>
    ///     Queues a message envelope in the outbox for reliable dispatch.
    /// </summary>
    /// <typeparam name="TPayload">The payload type.</typeparam>
    /// <param name="envelope">The message envelope.</param>
    /// <param name="target">The optional target.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task PublishViaOutboxAsync<TPayload>(
        HubMessageEnvelope<TPayload> envelope,
        HubTarget? target = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(envelope, nameof(envelope));

        if (_outboxStore is null || _serializationProvider is null)
            throw new InvalidOperationException("Outbox publishing requires an outbox store and serialization provider.");

        _validator.ValidateEnvelope(envelope);
        string tenantId = ResolveTenantId(envelope.TenantId);
        HubTarget resolvedTarget = target ?? HubTarget.All();
        HubMessageEnvelope<JsonElement> jsonEnvelope = new()
        {
            Id = envelope.Id,
            Type = envelope.Type,
            Version = envelope.Version,
            Timestamp = envelope.Timestamp,
            CorrelationId = envelope.CorrelationId,
            TenantId = tenantId,
            UserId = envelope.UserId,
            Payload = JsonSerializer.SerializeToElement(envelope.Payload)
        };
        HubOutboxCommand command = CreateCommand(jsonEnvelope, resolvedTarget);
        OutboxMessage outboxMessage = new()
        {
            Type = "Carcass.SignalR",
            Payload = _serializationProvider.Serialize(command),
            TenantId = tenantId,
            CorrelationId = envelope.CorrelationId,
            IdempotencyKey = envelope.Id.ToString("N"),
            OccurredAt = _timeProvider.GetUtcNow().UtcDateTime
        };
        await _outboxStore.AddAsync(outboxMessage, cancellationToken);
        if (_options.EnableMetrics)
            _metrics?.RecordOutboxQueued(typeof(THub).Name);
    }

    /// <summary>
    ///     Publishes a JSON envelope directly for outbox dispatch.
    /// </summary>
    /// <param name="envelope">The JSON envelope.</param>
    /// <param name="target">The target.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    async Task IHubPublisherBase.PublishEnvelopeAsync(
        HubMessageEnvelope<JsonElement> envelope,
        HubTarget target,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentVerifier.NotNull(envelope, nameof(envelope));
        ArgumentVerifier.NotNull(target, nameof(target));

        _validator.ValidateEnvelope(envelope);
        string tenantId = ResolveTenantId(envelope.TenantId);
        await SendAsync(envelope, target, tenantId, cancellationToken);
    }

    private async Task SendAsync<TPayload>(
        HubMessageEnvelope<TPayload> envelope,
        HubTarget target,
        string tenantId,
        CancellationToken cancellationToken
    )
    {
        IClientProxy proxy = ResolveProxy(target, tenantId);
        try
        {
            await proxy.SendCoreAsync(_options.ReceiveMethodName, [envelope], cancellationToken);
            if (_options.EnableMetrics)
                _metrics?.RecordPublished(typeof(THub).Name);
        }
        catch
        {
            if (_options.EnableMetrics)
                _metrics?.RecordPublishFailed(typeof(THub).Name);
            throw;
        }
    }

    private IClientProxy ResolveProxy(HubTarget target, string tenantId)
    {
        IHubClients clients = _hubContext.Clients;
        return target.Kind switch
        {
            HubTargetKind.All => clients.Group(TenantGroups.All(tenantId)),
            HubTargetKind.Group => clients.Group(TenantGroups.ScopeGroup(tenantId, target.GroupName!)),
            HubTargetKind.User => clients.User(TenantGroups.ScopeUser(tenantId, target.UserId!)),
            HubTargetKind.Connection => ResolveConnectionProxy(clients, target.ConnectionId!, tenantId),
            HubTargetKind.Connections => clients.Clients(ValidateConnections(target.ConnectionIds, tenantId)),
            HubTargetKind.ExcludeConnection => clients.GroupExcept(
                TenantGroups.All(tenantId),
                [target.ConnectionId!]
            ),
            _ => throw new InvalidOperationException($"Unsupported SignalR target kind '{target.Kind}'.")
        };
    }

    private IClientProxy ResolveConnectionProxy(IHubClients clients, string connectionId, string tenantId)
    {
        if (_connectionTracker is not null)
        {
            HubConnectionInfo? connection = _connectionTracker.Get(connectionId);
            if (connection is null)
                throw new InvalidOperationException($"Connection '{connectionId}' is not tracked.");
            if (!string.Equals(connection.TenantId, tenantId, StringComparison.Ordinal))
                throw new InvalidOperationException($"Connection '{connectionId}' does not belong to tenant '{tenantId}'.");
        }

        return clients.Client(connectionId);
    }

    private string[] ValidateConnections(IReadOnlyCollection<string> connectionIds, string tenantId)
    {
        if (_connectionTracker is not null)
        {
            foreach (string connectionId in connectionIds)
            {
                HubConnectionInfo? connection = _connectionTracker.Get(connectionId);
                if (connection is not null &&
                    !string.Equals(connection.TenantId, tenantId, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        $"Connection '{connectionId}' does not belong to tenant '{tenantId}'."
                    );
            }
        }

        return connectionIds.ToArray();
    }

    private string ResolveTenantId(string? envelopeTenantId)
    {
        string? tenantId = envelopeTenantId ?? _tenantIdAccessor?.TryGetTenantId();
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new InvalidOperationException("A tenant identifier is required for SignalR publication.");

        return tenantId;
    }

    private static HubOutboxCommand CreateCommand(
        HubMessageEnvelope<JsonElement> envelope,
        HubTarget target
    ) => new()
    {
        HubTypeName = typeof(THub).AssemblyQualifiedName ?? typeof(THub).FullName ?? typeof(THub).Name,
        TargetKind = target.Kind,
        GroupName = target.GroupName,
        UserId = target.UserId,
        ConnectionId = target.ConnectionId,
        ConnectionIds = target.ConnectionIds.ToList(),
        Envelope = envelope
    };
}