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

using System.Text.Json.Serialization;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.Aggregates.Abstracts;

namespace Carcass.Benchmarks;

internal sealed record CounterIncremented(int Amount) : IDomainEvent;

internal sealed record CounterIncrementedV1(int Amount) : IDomainEvent;

internal sealed record CounterIncrementedV2(int Amount) : IDomainEvent;

internal sealed class CounterAggregate : Aggregate
{
    public int Total { get; set; }

    protected override void When(IDomainEvent @event)
    {
        if (@event is CounterIncremented incremented)
            Total += incremented.Amount;
        else if (@event is CounterIncrementedV2 upgraded)
            Total += upgraded.Amount;
    }
}

[JsonSerializable(typeof(CounterIncremented))]
internal sealed partial class BenchmarkJsonContext : JsonSerializerContext;