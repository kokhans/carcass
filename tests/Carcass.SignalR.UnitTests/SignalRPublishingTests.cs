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
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.SignalR.Connections;
using Carcass.SignalR.Connections.Abstracts;
using Carcass.SignalR.Filters;
using Carcass.SignalR.Hubs;
using Carcass.SignalR.Messages;
using Carcass.SignalR.Metrics;
using Carcass.SignalR.Options;
using Carcass.SignalR.Outbox;
using Carcass.SignalR.Publishers;
using Carcass.SignalR.Publishers.Abstracts;
using Carcass.SignalR.Targeting;
using Carcass.SignalR.Testing;
using Carcass.SignalR.Validation;
using Carcass.SignalR.Validation.Abstracts;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Carcass.SignalR.UnitTests;

public sealed class SignalRPublishingTests
{
    [Fact]
    public async Task GivenAllTarget_WhenPublishAsync_ThenShouldSendEnvelopeToTenantAllGroup()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act
        await fixture.Publisher.PublishAsync(envelope, HubTarget.All());

        // Assert
        fixture.Clients.Received(1).Group(TenantGroups.All("tenant-a"));
        fixture.Proxy.VerifyProxySent(envelope);
        fixture.Metrics.GetSnapshot().Published.ShouldBe(1);
    }

    [Fact]
    public async Task GivenGroupTarget_WhenPublishAsync_ThenShouldUseTenantScopedGroup()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act
        await fixture.Publisher.PublishAsync(envelope, HubTarget.Group("orders"));

        // Assert
        fixture.Clients.Received(1).Group(TenantGroups.ScopeGroup("tenant-a", "orders"));
        fixture.Proxy.VerifyProxySent(envelope);
    }

    [Fact]
    public async Task GivenUserTarget_WhenPublishAsync_ThenShouldUseTenantScopedUser()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act
        await fixture.Publisher.PublishAsync(envelope, HubTarget.User("user-1"));

        // Assert
        fixture.Clients.Received(1).User(TenantGroups.ScopeUser("tenant-a", "user-1"));
        fixture.Proxy.VerifyProxySent(envelope);
    }

    [Fact]
    public async Task GivenConnectionTarget_WhenPublishAsync_ThenShouldValidateConnectionTenantAndSend()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        fixture.Tracker.Register(new HubConnectionInfo {ConnectionId = "connection-1"});
        fixture.Tracker.UpdateAuthentication("connection-1", null, "tenant-a");
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act
        await fixture.Publisher.PublishAsync(envelope, HubTarget.Connection("connection-1"));

        // Assert
        fixture.Clients.Received(1).Client("connection-1");
        fixture.Proxy.VerifyProxySent(envelope);
    }

    [Fact]
    public async Task GivenConnectionTargetForAnotherTenant_WhenPublishAsync_ThenShouldThrow()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        fixture.Tracker.Register(new HubConnectionInfo {ConnectionId = "connection-1"});
        fixture.Tracker.UpdateAuthentication("connection-1", null, "tenant-b");
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() =>
            fixture.Publisher.PublishAsync(envelope, HubTarget.Connection("connection-1"))
        );
    }

    [Fact]
    public async Task GivenConnectionsTarget_WhenPublishAsync_ThenShouldSendToAllConnections()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act
        await fixture.Publisher.PublishAsync(envelope, HubTarget.Connections(["connection-1", "connection-2"]));

        // Assert
        fixture.Clients.Received(1).Clients(Arg.Is<IReadOnlyList<string>>(ids =>
            ids.Count == 2 && ids.Contains("connection-1") && ids.Contains("connection-2")
        ));
        fixture.Proxy.VerifyProxySent(envelope);
    }

    [Fact]
    public async Task GivenExcludeConnectionTarget_WhenPublishAsync_ThenShouldUseGroupExcept()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act
        await fixture.Publisher.PublishAsync(envelope, HubTarget.ExcludeConnection("connection-1"));

        // Assert
        fixture.Clients.Received(1).GroupExcept(
            TenantGroups.All("tenant-a"),
            Arg.Is<IReadOnlyList<string>>(ids => ids.Count == 1 && ids[0] == "connection-1")
        );
    }

    [Fact]
    public async Task GivenEnvelopeWithoutTenant_WhenPublishAsync_ThenShouldThrow()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope(null, "payload");

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() => fixture.Publisher.PublishAsync(envelope));
    }

    [Fact]
    public void GivenInvalidEnvelope_WhenValidate_ThenShouldThrowValidationException()
    {
        // Arrange
        HubMessageValidator validator = new();
        HubMessageEnvelope<TestPayload> envelope = new()
        {
            Id = Guid.Empty,
            Type = string.Empty,
            Version = 0,
            Payload = new TestPayload {Name = "invalid"}
        };

        // Act & Assert
        Should.Throw<System.ComponentModel.DataAnnotations.ValidationException>(() =>
            validator.ValidateEnvelope(envelope)
        );
    }

    [Fact]
    public async Task GivenOutboxPublish_WhenDispatched_ThenShouldDeserializeAndSendEnvelope()
    {
        // Arrange
        PublisherFixture fixture = CreatePublisher();
        InMemoryOutboxStore outbox = new();
        SystemTextJsonProvider serializationProvider = new(new JsonSerializerOptions());
        HubPublisher<TestHub> outboxPublisher = new(
            fixture.HubContext,
            fixture.Tracker,
            fixture.Metrics,
            null,
            new HubMessageValidator(),
            outbox,
            serializationProvider,
            new Carcass.Testing.FixedTestTimeProvider(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)),
            new CarcassSignalROptions()
        );
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act
        await outboxPublisher.PublishViaOutboxAsync(envelope, HubTarget.Group("orders"));
        IReadOnlyList<OutboxMessage> pending = await outbox.GetPendingAsync(10, DateTime.MaxValue);
        pending.Count.ShouldBe(1);

        ServiceCollection services = new();
        services.AddSingleton(fixture.HubContext);
        services.AddSingleton(serializationProvider);
        services.AddSingleton(fixture.Tracker);
        services.AddSingleton(fixture.Metrics);
        using ServiceProvider provider = services.BuildServiceProvider();
        HubOutboxDispatcher dispatcher = new(provider, serializationProvider, fixture.Metrics);
        await dispatcher.DispatchAsync(pending[0]);

        // Assert
        _ = fixture.Proxy.Received(1).SendCoreAsync(
            "ReceiveMessage",
            Arg.Is<object?[]>(args => args.Length == 1 && args[0] is HubMessageEnvelope<JsonElement>),
            Arg.Any<CancellationToken>()
        );
        fixture.Clients.Received(1).Group(TenantGroups.ScopeGroup("tenant-a", "orders"));
    }

    [Fact]
    public async Task GivenRecordingPublisher_WhenPublishing_ThenShouldRecordPublication()
    {
        // Arrange
        RecordingHubPublisher<TestHub> publisher = new();
        HubMessageEnvelope<TestPayload> envelope = CreateEnvelope("tenant-a", "payload");

        // Act
        await publisher.PublishAsync(envelope, HubTarget.User("user-1"));
        await publisher.PublishViaOutboxAsync(envelope, HubTarget.All());

        // Assert
        publisher.Publications.Count.ShouldBe(2);
        publisher.Publications[0].Target.Kind.ShouldBe(HubTargetKind.User);
        publisher.Publications[1].ViaOutbox.ShouldBeTrue();
        publisher.Clear();
        publisher.Publications.ShouldBeEmpty();
    }

    [Fact]
    public void GivenTracker_WhenConnectionsRegistered_ThenShouldTrackTenantAndAuthenticationRefresh()
    {
        // Arrange
        HubConnectionTracker tracker = new();
        HubConnectionInfo connection = new()
        {
            ConnectionId = "connection-1"
        };

        // Act
        tracker.Register(connection);
        tracker.UpdateAuthentication("connection-1", "user-1", "tenant-a");
        tracker.AddToGroup("connection-1", TenantGroups.ScopeGroup("tenant-a", "orders"));
        tracker.UpdateAuthentication("connection-1", "user-2", "tenant-b");

        // Assert
        tracker.Get("connection-1").ShouldBeSameAs(connection);
        connection.UserId.ShouldBe("user-2");
        connection.TenantId.ShouldBe("tenant-b");
        tracker.IsInTenant("connection-1", "tenant-b").ShouldBeTrue();
        tracker.GetConnections("tenant-a").ShouldBeEmpty();
        tracker.RemoveFromGroup("connection-1", TenantGroups.ScopeGroup("tenant-a", "orders"));
        tracker.Unregister("connection-1");
        tracker.Get("connection-1").ShouldBeNull();
    }

    [Fact]
    public void GivenFilterErrors_WhenInvoking_ThenShouldMapToSafeHubException()
    {
        // Arrange
        HubMetrics metrics = new();
        CarcassHubErrorFilter filter = new(metrics);
        HubInvocationContext invocationContext = CreateInvocationContext();

        // Act & Assert
        HubException exception = Should.Throw<HubException>(() =>
            filter.InvokeMethodAsync(invocationContext, _ => throw new ArgumentException("secret")).AsTask()
        );
        exception.Message.ShouldBe("Invalid request.");
        metrics.GetSnapshot().Errors.ShouldBe(1);
    }


    [Fact]
    public async Task GivenTrackedConnection_WhenTenantFilterInvokes_ThenShouldOpenAndRestoreTenantScope()
    {
        // Arrange
        HubConnectionTracker tracker = new();
        tracker.Register(new HubConnectionInfo {ConnectionId = "connection-1"});
        tracker.UpdateAuthentication("connection-1", "user-1", "tenant-a");
        Carcass.Multitenancy.Core.Accessors.TenantAccessor<Carcass.Testing.TestTenant> accessor = new();
        TenantHubFilter<Carcass.Testing.TestTenant> filter = new(tracker, new TestTenantStore(), accessor);
        HubInvocationContext invocationContext = CreateInvocationContext();

        // Act
        object? result = await filter.InvokeMethodAsync(
            invocationContext,
            _ =>
            {
                accessor.TryGetTenantId().ShouldBe("tenant-a");
                return ValueTask.FromResult<object?>("ok");
            }
        );

        // Assert
        result.ShouldBe("ok");
        accessor.TryGetTenantId().ShouldBeNull();
    }

    [Fact]
    public async Task GivenUntrackedConnection_WhenTenantFilterInvokes_ThenShouldThrowHubException()
    {
        // Arrange
        Carcass.Multitenancy.Core.Accessors.TenantAccessor<Carcass.Testing.TestTenant> accessor = new();
        TenantHubFilter<Carcass.Testing.TestTenant> filter = new(
            new HubConnectionTracker(),
            new TestTenantStore(),
            accessor
        );
        HubInvocationContext invocationContext = CreateInvocationContext();

        // Act & Assert
        await Should.ThrowAsync<HubException>(() =>
            filter.InvokeMethodAsync(invocationContext, _ => ValueTask.FromResult<object?>(null)).AsTask()
        );
    }

    [Fact]
    public void GivenSignalROptions_WhenAddCarcassSignalR_ThenShouldRegisterDefaultServices()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddLogging();

        // Act
        services.AddCarcassSignalR(options => options.ReceiveMethodName = "OnMessage");

        // Assert
        services.Any(descriptor => descriptor.ServiceType == typeof(CarcassSignalROptions)).ShouldBeTrue();
        services.Any(descriptor => descriptor.ServiceType == typeof(IHubConnectionTracker)).ShouldBeTrue();
        services.Any(descriptor => descriptor.ServiceType == typeof(IHubMessageValidator)).ShouldBeTrue();
        services.Any(descriptor => descriptor.ServiceType == typeof(HubMetrics)).ShouldBeTrue();
    }

    private static HubInvocationContext CreateInvocationContext()
    {
        HubCallerContext hubCallerContext = Substitute.For<HubCallerContext>();
        hubCallerContext.ConnectionId.Returns("connection-1");
        System.Reflection.MethodInfo method = typeof(TestHub).GetMethod(nameof(TestHub.Echo))!;
        ServiceCollection services = new();
        services.AddOptions();
        return new HubInvocationContext(
            hubCallerContext,
            services.BuildServiceProvider(),
            new TestHub(),
            method,
            []
        );
    }

    private static PublisherFixture CreatePublisher()
    {
        ISingleClientProxy proxy = Substitute.For<ISingleClientProxy>();
        IHubClients clients = Substitute.For<IHubClients>();
        clients.Group(Arg.Any<string>()).Returns(proxy);
        clients.User(Arg.Any<string>()).Returns(proxy);
        clients.Client(Arg.Any<string>()).Returns(proxy);
        clients.Clients(Arg.Any<IReadOnlyList<string>>()).Returns(proxy);
        clients.GroupExcept(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns(proxy);
        IHubContext<TestHub> hubContext = Substitute.For<IHubContext<TestHub>>();
        hubContext.Clients.Returns(clients);
        HubConnectionTracker tracker = new();
        HubMetrics metrics = new();
        HubPublisher<TestHub> publisher = new(
            hubContext,
            tracker,
            metrics,
            null,
            new HubMessageValidator(),
            null,
            null,
            new Carcass.Testing.FixedTestTimeProvider(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)),
            new CarcassSignalROptions()
        );
        return new PublisherFixture(publisher, hubContext, clients, proxy, tracker, metrics);
    }

    private static HubMessageEnvelope<TestPayload> CreateEnvelope(string? tenantId, string name) =>
        HubMessageEnvelope<TestPayload>.Create(new TestPayload {Name = name}, "correlation-1", tenantId, "user-1");

    private sealed record PublisherFixture(
        HubPublisher<TestHub> Publisher,
        IHubContext<TestHub> HubContext,
        IHubClients Clients,
        ISingleClientProxy Proxy,
        HubConnectionTracker Tracker,
        HubMetrics Metrics
    );

    public sealed class TestHub : CarcassHub
    {
        private readonly string _prefix = "echo:";

        public string Echo(string value) => $"{_prefix}{value}";
    }

    public sealed class TestPayload
    {
        public string Name { get; init; } = string.Empty;
    }

    private sealed class
        TestTenantStore : Carcass.Multitenancy.Core.Stores.Abstracts.ITenantStore<Carcass.Testing.TestTenant>
    {
        public Task<Carcass.Testing.TestTenant?> LoadTenantAsync(
            string tenantId,
            CancellationToken cancellationToken = default
        ) => Task.FromResult<Carcass.Testing.TestTenant?>(new Carcass.Testing.TestTenant(tenantId));

        public Task SaveTenantAsync(
            Carcass.Testing.TestTenant tenant,
            CancellationToken cancellationToken = default
        ) => Task.CompletedTask;
    }
}

internal static class ClientProxyAssertions
{
    public static void
        VerifyProxySent<TPayload>(this ISingleClientProxy proxy, HubMessageEnvelope<TPayload> envelope) =>
        proxy.Received(1).SendCoreAsync(
            "ReceiveMessage",
            Arg.Is<object?[]>(args => args.Length == 1 && ReferenceEquals(args[0], envelope)),
            Arg.Any<CancellationToken>()
        );
}