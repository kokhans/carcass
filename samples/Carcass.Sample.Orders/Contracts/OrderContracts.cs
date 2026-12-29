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

using System.ComponentModel.DataAnnotations;
using Carcass.Sample.Orders.Domain;

namespace Carcass.Sample.Orders.Contracts;

public sealed record PlaceOrderRequest
{
    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Amount { get; init; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; init; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string CustomerName { get; init; } = string.Empty;
}

public sealed record PlaceOrderCommand(
    OrderId OrderId,
    decimal Amount,
    string Currency,
    string CustomerName
);

public sealed record PlaceOrderResponse(Guid OrderId);

public sealed record CompleteOrderCommand(OrderId OrderId);

public sealed record OrderView(
    Guid OrderId,
    decimal Amount,
    string Currency,
    string CustomerName,
    string Status
);

public sealed record OutboxProcessResponse(int Processed);