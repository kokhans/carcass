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

using Carcass.Core.Exceptions;
using Carcass.Sample.Orders.Domain;
using Shouldly;
using Xunit;

namespace Carcass.Sample.Orders.UnitTests;

public sealed class OrderBehaviorTests
{
    [Fact]
    public void GivenNewOrder_WhenPlaced_ThenShouldRecordPlacedEventAndState()
    {
        Order order = new() { Id = OrderId.New().Value };
        OrderAmount amount = OrderAmount.Create(42.5m, "usd");

        order.Place(amount, "Ada Lovelace");

        order.Status.ShouldBe("Placed");
        order.Amount.ShouldBe(42.5m);
        order.Currency.ShouldBe("USD");
        order.CustomerName.ShouldBe("Ada Lovelace");
        order.DomainEvents.Count.ShouldBe(1);
        OrderPlaced placed = order.DomainEvents.OfType<OrderPlaced>().Single();
        placed.OrderId.ShouldBe(order.Id);
        placed.Amount.ShouldBe(42.5m);
        placed.Currency.ShouldBe("USD");
    }

    [Fact]
    public void GivenPlacedOrder_WhenCompleted_ThenShouldChangeStatusAndRecordCompletedEvent()
    {
        Order order = new() { Id = OrderId.New().Value };
        order.Place(OrderAmount.Create(15m, "eur"), "Grace Hopper");
        order.ClearDomainEvents();

        order.Complete();

        order.Status.ShouldBe("Completed");
        order.DomainEvents.Count.ShouldBe(1);
        order.DomainEvents.Single().ShouldBeOfType<OrderCompleted>().OrderId.ShouldBe(order.Id);
    }

    [Fact]
    public void GivenCompletedOrder_WhenCompletedAgain_ThenShouldThrowDomainException()
    {
        Order order = new() { Id = OrderId.New().Value };
        order.Place(OrderAmount.Create(15m, "eur"), "Grace Hopper");
        order.Complete();

        DomainException exception = Should.Throw<DomainException>(order.Complete);

        exception.Code.ShouldBe("orders.invalid-state");
        exception.Kind.ShouldBe(DomainFailureKind.Conflict);
    }

    [Fact]
    public void GivenOrderAmounts_WhenValuesMatch_ThenShouldUseValueEquality()
    {
        OrderAmount first = OrderAmount.Create(10m, "usd");
        OrderAmount second = OrderAmount.Create(10m, "USD");
        OrderAmount different = OrderAmount.Create(11m, "USD");

        first.ShouldBe(second);
        first.ShouldNotBe(different);
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }
}