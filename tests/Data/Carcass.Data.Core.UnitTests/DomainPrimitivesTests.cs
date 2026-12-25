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

using Carcass.Data.Core.Domain.Aggregates;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.Domain.Entities;
using Carcass.Data.Core.Domain.ValueObjects;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;
using Shouldly;
using Xunit;

namespace Carcass.Data.Core.UnitTests;

public sealed class DomainPrimitivesTests
{
    [Fact]
    public void GivenEntities_WhenComparingIdentity_ThenShouldUseTypeAndIdentifier()
    {
        Guid id = Guid.NewGuid();
        Order order = new(id);
        Order same = new(id);
        Order other = new(Guid.NewGuid());
        Customer customer = new(id);

        order.ShouldBe(same);
        (order == same).ShouldBeTrue();
        order.GetHashCode().ShouldBe(same.GetHashCode());
        order.ShouldNotBe(other);
        (order != other).ShouldBeTrue();
        order.Equals(customer).ShouldBeFalse();
    }

    [Fact]
    public void GivenTransientEntities_WhenComparing_ThenShouldUseReferenceEquality()
    {
        Order first = new();
        Order second = new();

        first.Equals(first).ShouldBeTrue();
        first.Equals(second).ShouldBeFalse();
        (first == second).ShouldBeFalse();
    }

    [Fact]
    public void GivenAggregateRoot_WhenRaisingDomainEvents_ThenShouldExposeAndClearThem()
    {
        OrderAggregate aggregate = new(Guid.NewGuid());

        aggregate.Place();

        aggregate.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderPlaced>();
        aggregate.ClearDomainEvents();
        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void GivenValueObjects_WhenComparingComponents_ThenShouldUseStructuralEquality()
    {
        Money first = new(10m, "USD");
        Money same = new(10m, "USD");
        Money differentAmount = new(11m, "USD");
        OtherMoney differentType = new(10m, "USD");

        first.ShouldBe(same);
        (first == same).ShouldBeTrue();
        first.GetHashCode().ShouldBe(same.GetHashCode());
        first.ShouldNotBe(differentAmount);
        first.Equals(differentType).ShouldBeFalse();
        (first != differentAmount).ShouldBeTrue();
    }

    [Fact]
    public void GivenEventSourcedAggregate_WhenApplyingAndLoadingEvents_ThenShouldAlignDomainEventCollection()
    {
        OrderEventSourced aggregate = new() { Id = Guid.NewGuid() };
        OrderPlaced placed = new("created");

        aggregate.Apply(placed);
        aggregate.DomainEvents.ShouldHaveSingleItem();
        aggregate.Version.ShouldBe(0);
        aggregate.ClearDomainEvents();
        aggregate.DomainEvents.ShouldBeEmpty();

        aggregate.Load(0, [placed]);
        aggregate.Status.ShouldBe("created");
        aggregate.DomainEvents.ShouldBeEmpty();
    }

    private sealed class Order : Entity<Guid>
    {
        public Order()
        {
        }

        public Order(Guid id) : base(id)
        {
        }
    }

    private sealed class Customer : Entity<Guid>
    {
        public Customer(Guid id) : base(id)
        {
        }
    }

    private sealed class OrderAggregate : AggregateRoot<Guid>
    {
        public OrderAggregate(Guid id) : base(id)
        {
        }

        public void Place() =>
            RaiseDomainEvent(new OrderPlaced("created"));
    }

    private sealed class OrderEventSourced : Aggregate
    {
        public string? Status { get; private set; }

        protected override void When(IDomainEvent @event)
        {
            if (@event is OrderPlaced placed)
                Status = placed.Status;
        }
    }

    private sealed record OrderPlaced(string Status) : IDomainEvent;

    private sealed class Money : ValueObject
    {
        public Money(decimal amount, string currency)
        {
            Amount = amount;
            Currency = currency;
        }

        public decimal Amount { get; }

        public string Currency { get; }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }

    private sealed class OtherMoney : ValueObject
    {
        public OtherMoney(decimal amount, string currency)
        {
            Amount = amount;
            Currency = currency;
        }

        public decimal Amount { get; }

        public string Currency { get; }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }
}