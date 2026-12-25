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
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;

namespace Carcass.Sample.Orders.Domain;

public sealed class Order : Aggregate
{
    public decimal Amount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string Status { get; set; } = "New";

    public void Place(OrderAmount amount, string customerName)
    {
        if (Status != "New")
            throw new DomainException(
                "Only a new order can be placed.",
                "orders.invalid-state",
                DomainFailureKind.Conflict
            );
        if (string.IsNullOrWhiteSpace(customerName))
            throw new DomainException(
                "Customer name is required.",
                "orders.invalid-customer",
                DomainFailureKind.Validation
            );

        Apply(new OrderPlaced(Id, amount.Amount, amount.Currency, customerName.Trim()));
    }

    public void Complete()
    {
        if (Status != "Placed")
            throw new DomainException(
                "Only a placed order can be completed.",
                "orders.invalid-state",
                DomainFailureKind.Conflict
            );

        Apply(new OrderCompleted(Id));
    }

    protected override void When(IDomainEvent @event)
    {
        switch (@event)
        {
            case OrderPlaced placed:
                Amount = placed.Amount;
                Currency = placed.Currency;
                CustomerName = placed.CustomerName;
                Status = "Placed";
                break;
            case OrderCompleted:
                Status = "Completed";
                break;
        }
    }
}