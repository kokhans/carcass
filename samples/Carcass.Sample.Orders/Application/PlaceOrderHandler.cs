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
using Carcass.Data.Core.EventSourcing.Aggregates.Repositories.Abstracts;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.Data.Core.Sessions.Extensions;
using Carcass.Data.EntityFrameworkCore.Sessions.Abstracts;
using Carcass.Sample.Orders.Contracts;
using Carcass.Sample.Orders.Domain;

namespace Carcass.Sample.Orders.Application;

public sealed class PlaceOrderHandler(
    IAggregateRepository aggregateRepository,
    IOutboxStore outboxStore,
    IEntityFrameworkCoreSession session
)
{
    public async Task<Guid> HandleAsync(PlaceOrderCommand command, CancellationToken cancellationToken = default)
    {
        OrderAmount amount = OrderAmount.Create(command.Amount, command.Currency);
        Order order = new() { Id = command.OrderId.Value };
        order.Place(amount, command.CustomerName);
        OrderPlaced orderPlaced = (OrderPlaced) order.DomainEvents.Single();
        string outboxPayload = JsonSerializer.Serialize(orderPlaced, OrdersJsonContext.Default.OrderPlaced);

        await session.ExecuteInTransactionAsync(
            async token =>
            {
                await aggregateRepository.SaveAggregateAsync(order, token);
                await outboxStore.AddAsync(
                    new OutboxMessage
                    {
                        Type = OrderEventNames.OrderPlaced,
                        Payload = outboxPayload,
                        IdempotencyKey = $"order-placed:{order.Id:D}"
                    },
                    token
                );
            },
            cancellationToken
        );

        return order.Id;
    }
}