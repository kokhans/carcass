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

using Carcass.Data.Core.Outbox;
using Carcass.Http.Validation;
using Carcass.Sample.Orders.Application;
using Carcass.Sample.Orders.Contracts;
using Carcass.Sample.Orders.Data;
using Carcass.Sample.Orders.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Carcass.Sample.Orders;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        builder.Services.AddCarcassLoggerAdapterFactory();
        builder.Services.AddCarcassHttp();
        builder.Services.AddCarcassOpenApi(options =>
        {
            options.Title = "Carcass Orders sample";
            options.Version = "1.0.0";
        });
        string connectionString = builder.Configuration.GetConnectionString("Orders")
                                  ?? "Data Source=orders-sample.db";
        builder.Services.AddOrdersSample(options => options.UseSqlite(connectionString));
        builder.Services.AddHostedService<OutboxWorker>();

        WebApplication app = builder.Build();
        using (IServiceScope scope = app.Services.CreateScope())
        {
            OrdersDbContext dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        app.UseCarcassHttp();
        app.MapGet("/", () => Results.Ok(new { name = "Carcass Orders sample" }));
        app.MapGet(
            "/orders/{orderId:guid}",
            async (Guid orderId, GetOrderHandler handler, CancellationToken cancellationToken) =>
            {
                OrderView? order = await handler.HandleAsync(orderId, cancellationToken);
                return order is null ? Results.NotFound() : Results.Ok(order);
            }
        );
        app.MapPost(
            "/orders",
            async (
                PlaceOrderRequest request,
                HttpContext httpContext,
                PlaceOrderHandler handler,
                CancellationToken cancellationToken
            ) =>
            {
                IResult? validationFailure = await request.ValidateAsync(httpContext, cancellationToken);
                if (validationFailure is not null)
                    return validationFailure;

                Guid orderId = await handler.HandleAsync(
                    new PlaceOrderCommand(
                        OrderId.New(),
                        request.Amount,
                        request.Currency,
                        request.CustomerName
                    ),
                    cancellationToken
                );
                return Results.Created($"/orders/{orderId}", new PlaceOrderResponse(orderId));
            }
        );
        app.MapPost(
            "/orders/{orderId:guid}/complete",
            async (
                Guid orderId,
                CompleteOrderHandler handler,
                CancellationToken cancellationToken
            ) =>
            {
                await handler.HandleAsync(new CompleteOrderCommand(new OrderId(orderId)), cancellationToken);
                return Results.NoContent();
            }
        );
        app.MapPost(
            "/outbox/process",
            async (
                OutboxProcessor processor,
                SampleOutboxHandler handler,
                CancellationToken cancellationToken
            ) =>
            {
                int processed = await processor.ProcessBatchAsync(
                    32,
                    handler.HandleAsync,
                    cancellationToken: cancellationToken
                );
                return Results.Ok(new OutboxProcessResponse(processed));
            }
        );

        await app.RunAsync();
    }
}