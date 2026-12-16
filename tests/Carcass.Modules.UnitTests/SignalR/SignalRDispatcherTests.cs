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

using Carcass.SignalR.Dispatchers;
using Carcass.SignalR.Dispatchers.Abstracts;
using Carcass.SignalR.Hubs.Abstracts;
using Carcass.SignalR.Messages.Abstracts;
using Carcass.SignalR.Publishers.Abstracts;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.SignalR;

public sealed class SignalRDispatcherTests
{
    [Fact]
    public async Task GivenRegisteredPublisher_WhenDispatchAsync_ThenShouldForwardMessageToPublisher()
    {
        // Arrange
        TestPublisher publisher = new(new Mock<IHubContext<TestHub>>().Object);
        ServiceCollection services = new();
        services.AddSingleton<HubPublisher<TestHub, TestMessage>>(publisher);
        services.AddCarcassSignalRMessageDispatcher();
        using ServiceProvider provider = services.BuildServiceProvider();
        IMessageDispatcher dispatcher = provider.GetRequiredService<IMessageDispatcher>();
        TestMessage message = new();

        // Act
        await dispatcher.DispatchAsync<TestHub, TestMessage>(message);

        // Assert
        publisher.Received.ShouldBeSameAs(message);
    }

    [Fact]
    public async Task GivenNullMessage_WhenDispatchAsync_ThenShouldThrowArgumentNullException()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddSingleton<HubPublisher<TestHub, TestMessage>>(
            new TestPublisher(new Mock<IHubContext<TestHub>>().Object)
        );
        services.AddCarcassSignalRMessageDispatcher();
        using ServiceProvider provider = services.BuildServiceProvider();
        IMessageDispatcher dispatcher = provider.GetRequiredService<IMessageDispatcher>();

        // Act & Assert
        await Should.ThrowAsync<ArgumentNullException>(() =>
            dispatcher.DispatchAsync<TestHub, TestMessage>(null!)
        );
    }

    [Fact]
    public void GivenPublisherAndDispatcherRegistrations_WhenRegistered_ThenShouldUseSingletonLifetime()
    {
        // Arrange
        ServiceCollection services = new();

        // Act
        services.AddCarcassSignalRPublisher<TestPublisher>();
        services.AddCarcassSignalRMessageDispatcher();

        // Assert
        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(HubPublisher<TestHub, TestMessage>) &&
            descriptor.ImplementationType == typeof(TestPublisher) &&
            descriptor.Lifetime == ServiceLifetime.Singleton
        );
        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(TestPublisher) &&
            descriptor.Lifetime == ServiceLifetime.Singleton
        );
        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IMessageDispatcher) &&
            descriptor.ImplementationType == typeof(SignalRMessageDispatcher) &&
            descriptor.Lifetime == ServiceLifetime.Singleton
        );
    }

    public sealed class TestHub : AuthorizeHub;

    public sealed class TestMessage : IMessage;

    public sealed class TestPublisher(IHubContext<TestHub> hubContext) : HubPublisher<TestHub, TestMessage>(hubContext)
    {
        public TestMessage? Received { get; private set; }

        public override Task SendAsync(TestMessage message, CancellationToken cancellationToken = default)
        {
            Received = message;
            return Task.CompletedTask;
        }
    }
}
