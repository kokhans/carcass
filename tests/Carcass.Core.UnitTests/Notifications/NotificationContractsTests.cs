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

using Carcass.Core.Notifications;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Notifications;

public sealed class NotificationContractsTests
{
    [Fact]
    public async Task GivenNotification_WhenHandled_ThenShouldInvokeHandler()
    {
        // Arrange
        TestNotification notification = new("payload");
        TestNotificationHandler handler = new();

        // Act
        await handler.HandleAsync(notification);

        // Assert
        handler.Notification.ShouldBeSameAs(notification);
    }

    private sealed record TestNotification(string Payload) : INotification;

    private sealed class TestNotificationHandler : INotificationHandler<TestNotification>
    {
        public TestNotification? Notification { get; private set; }

        public Task HandleAsync(
            TestNotification notification,
            CancellationToken cancellationToken = default
        )
        {
            Notification = notification;

            return Task.CompletedTask;
        }
    }
}