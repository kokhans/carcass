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
using System.Text.Json.Serialization;
using Carcass.Core.Json.Providers;
using Carcass.Data.Core.Domain.DomainEvents;
using Carcass.Data.Core.EventSourcing.DomainEvents.Registry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Carcass.AotSmoke;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        DomainEventTypeRegistry standaloneRegistry = new();
        standaloneRegistry.Register<SmokeEvent>(
            "smoke.event",
            1,
            serializer: static (_, domainEvent) =>
                JsonSerializer.Serialize(domainEvent, SmokeJsonContext.Default.SmokeEvent),
            deserializer: static (_, payload) =>
                JsonSerializer.Deserialize(payload, SmokeJsonContext.Default.SmokeEvent)
        );
        SystemTextJsonProvider provider = new(
            new JsonSerializerOptions { TypeInfoResolver = SmokeJsonContext.Default }
        );
        DomainEventTypeRegistration registration = standaloneRegistry.GetRegistration("smoke.event");
        SmokeEvent original = new("aot");

        string payload = registration.Serialize(provider, original);
        SmokeEvent roundTrip = (SmokeEvent) registration.Deserialize(provider, payload);
        if (roundTrip.Value != "aot")
            return 1;

        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.AddCarcassHttp();
        builder.Services.AddCarcassEventSourcingDomainEvents();
        builder.Services.AddCarcassDomainEvent<SmokeEvent>(
            "smoke.event",
            1,
            serializer: static (_, domainEvent) =>
                JsonSerializer.Serialize(domainEvent, SmokeJsonContext.Default.SmokeEvent),
            deserializer: static (_, payload) =>
                JsonSerializer.Deserialize(payload, SmokeJsonContext.Default.SmokeEvent)
        );
        WebApplication app = builder.Build();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapGet(
            "/smoke",
            static (IDomainEventTypeRegistry eventTypeRegistry) =>
            {
                DomainEventTypeRegistration endpointRegistration = eventTypeRegistry.GetRegistration("smoke.event");
                string endpointPayload = endpointRegistration.Serialize(
                    new SystemTextJsonProvider(
                        new JsonSerializerOptions { TypeInfoResolver = SmokeJsonContext.Default }
                    ),
                    new SmokeEvent("endpoint")
                );
                SmokeEvent restored = (SmokeEvent) endpointRegistration.Deserialize(
                    new SystemTextJsonProvider(
                        new JsonSerializerOptions { TypeInfoResolver = SmokeJsonContext.Default }
                    ),
                    endpointPayload
                );
                return Results.Json(
                    new SmokeEndpointResponse(restored.Value),
                    SmokeJsonContext.Default.SmokeEndpointResponse
                );
            }
        );

        await app.StartAsync();
        IServer server = app.Services.GetRequiredService<IServer>();
        IServerAddressesFeature? addresses = server.Features.Get<IServerAddressesFeature>();
        string? address = addresses?.Addresses.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(address))
        {
            await app.StopAsync();
            return 1;
        }

        using HttpClient client = new();
        using HttpResponseMessage response = await client.GetAsync($"{address}/smoke");
        string body = await response.Content.ReadAsStringAsync();
        await app.StopAsync();

        if (!response.IsSuccessStatusCode || !body.Contains("endpoint", StringComparison.Ordinal))
            return 1;

        Console.WriteLine("Carcass AOT smoke passed.");
        return 0;
    }
}

internal sealed record SmokeEvent(string Value) : IDomainEvent;

internal sealed record SmokeEndpointResponse(string Value);

[JsonSerializable(typeof(SmokeEvent))]
[JsonSerializable(typeof(SmokeEndpointResponse))]
internal sealed partial class SmokeJsonContext : JsonSerializerContext;