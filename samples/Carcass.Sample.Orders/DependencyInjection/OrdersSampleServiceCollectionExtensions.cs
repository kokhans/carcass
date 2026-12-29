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
using Carcass.Core.Serialization.Abstracts;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Outbox;
using Carcass.Data.Core.Outbox.Abstracts;
using Carcass.Sample.Orders.Application;
using Carcass.Sample.Orders.Data;
using Carcass.Sample.Orders.Domain;
using Microsoft.EntityFrameworkCore;

namespace Microsoft.Extensions.DependencyInjection;

public static class OrdersSampleServiceCollectionExtensions
{
    public static IServiceCollection AddOrdersSample(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureDbContext
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configureDbContext);

        services.AddSingleton<ISerializationProvider>(_ =>
            new SystemTextJsonProvider(new JsonSerializerOptions())
        );
        services.AddCarcassEventSourcingDomainEvents();
        services.AddCarcassDomainEvent<OrderPlaced>(
            OrderEventNames.OrderPlaced,
            1,
            serializer: static (_, domainEvent) =>
                JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderPlaced),
            deserializer: static (_, payload) =>
                JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderPlaced)
        );
        services.AddCarcassDomainEvent<OrderCompleted>(
            OrderEventNames.OrderCompleted,
            1,
            serializer: static (_, domainEvent) =>
                JsonSerializer.Serialize(domainEvent, OrdersJsonContext.Default.OrderCompleted),
            deserializer: static (_, payload) =>
                JsonSerializer.Deserialize(payload, OrdersJsonContext.Default.OrderCompleted)
        );
        services.AddDbContext<OrdersDbContext>(configureDbContext);
        services.AddCarcassEntityFrameworkCoreSession<OrdersDbContext>();
        services.AddCarcassEntityFrameworkCoreEventStore<OrdersDbContext>();
        services.AddCarcassEntityFrameworkCoreOutboxStore<OrdersDbContext>();
        services.AddCarcassEntityFrameworkCoreInboxStore<OrdersDbContext>();
        services.AddCarcassEventSourcedAggregateRepository();
        services.AddScoped<PlaceOrderHandler>();
        services.AddScoped<CompleteOrderHandler>();
        services.AddScoped<GetOrderHandler>();
        services.AddScoped<SampleOutboxHandler>();
        services.AddScoped<OutboxProcessor>(serviceProvider =>
            new OutboxProcessor(
                serviceProvider.GetRequiredService<IOutboxStore>(),
                serviceProvider.GetService<TimeProvider>()
            )
        );
        return services;
    }
}