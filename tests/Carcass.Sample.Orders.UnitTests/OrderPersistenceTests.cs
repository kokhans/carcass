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

using Carcass.Data.Core.EventSourcing.EventStores.Abstracts;
using Carcass.Data.Core.EventSourcing.Events;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.Sample.Orders.Application;
using Carcass.Sample.Orders.Contracts;
using Carcass.Sample.Orders.Data;
using Carcass.Sample.Orders.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Carcass.Sample.Orders.UnitTests;

public sealed class OrderPersistenceTests
{
    [Fact]
    public async Task GivenPlaceOrderCommand_WhenHandled_ThenShouldPersistEventsAndOutboxAndProcessOnce()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        ServiceCollection services = new();
        services.AddOrdersSample(options => options.UseSqlite(connection));
        using ServiceProvider provider = services.BuildServiceProvider();

        using (IServiceScope scope = provider.CreateScope())
        {
            OrdersDbContext dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        Guid orderId;
        using (IServiceScope scope = provider.CreateScope())
        {
            PlaceOrderHandler handler = scope.ServiceProvider.GetRequiredService<PlaceOrderHandler>();
            orderId = await handler.HandleAsync(
                new PlaceOrderCommand(OrderId.New(), 42.5m, "usd", "Ada Lovelace")
            );
        }

        using (IServiceScope scope = provider.CreateScope())
        {
            IEventStore eventStore = scope.ServiceProvider.GetRequiredService<IEventStore>();
            IReadOnlyList<StoredEvent> events = await eventStore.LoadEventsAsync(nameof(Order), orderId);
            events.Count.ShouldBe(1);
            events[0].EventType.ShouldBe(OrderEventNames.OrderPlaced);

            IOutboxStore outboxStore = scope.ServiceProvider.GetRequiredService<IOutboxStore>();
            IReadOnlyList<OutboxMessage> pending = await outboxStore.GetPendingAsync(10, DateTime.UtcNow);
            pending.Count.ShouldBe(1);
            pending[0].Type.ShouldBe(OrderEventNames.OrderPlaced);

            OutboxProcessor processor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();
            int firstProcessed = await processor.ProcessBatchAsync(32, static (_, _) => Task.CompletedTask);
            int secondProcessed = await processor.ProcessBatchAsync(32, static (_, _) => Task.CompletedTask);
            firstProcessed.ShouldBe(1);
            secondProcessed.ShouldBe(0);
        }

        using (IServiceScope scope = provider.CreateScope())
        {
            GetOrderHandler handler = scope.ServiceProvider.GetRequiredService<GetOrderHandler>();
            OrderView? view = await handler.HandleAsync(orderId);
            view.ShouldNotBeNull();
            view.Status.ShouldBe("Placed");
            view.Amount.ShouldBe(42.5m);
            view.Currency.ShouldBe("USD");
        }
    }
}