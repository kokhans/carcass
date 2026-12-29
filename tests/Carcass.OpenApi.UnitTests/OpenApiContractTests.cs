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

using System.Net;
using System.Text.Json;
using Carcass.Core;
using Carcass.OpenApi.Conventions;
using Carcass.OpenApi.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Carcass.OpenApi.UnitTests;

public sealed class OpenApiContractTests
{
    [Fact]
    public void GivenGenericAndStrongTypes_WhenSchemaConventionsResolve_ThenShouldProduceDeterministicIds()
    {
        // Act & Assert
        OpenApiSchemaConventions.GetSchemaReferenceId(typeof(Result<SampleResponse>))
            .ShouldBe("ResultOfSampleResponse");
        OpenApiSchemaConventions.GetSchemaReferenceId(typeof(List<OrderId>)).ShouldBe("ListOfOrderId");
        OpenApiSchemaConventions.GetSchemaReferenceId(typeof(OrderId[])).ShouldBe("OrderIdArray");
        OpenApiSchemaConventions.IsStronglyTypedId(typeof(OrderId)).ShouldBeTrue();
        OpenApiSchemaConventions.IsStronglyTypedId(typeof(Guid)).ShouldBeFalse();
    }

    [Fact]
    public void GivenInvalidOpenApiOptions_WhenAddCarcassOpenApi_ThenShouldThrow()
    {
        // Arrange
        ServiceCollection services = new();

        // Act & Assert
        InvalidOperationException exception = Should.Throw<InvalidOperationException>(() =>
            services.AddCarcassOpenApi(options =>
            {
                options.Ui.Route = "openapi/ui";
                options.Documents = [new CarcassOpenApiDocumentOptions { Name = "v1" }];
            })
        );
        exception.Message.ShouldContain("UI route");
    }

    [Fact]
    public async Task GivenControllers_WhenOpenApiDocumentRequested_ThenShouldContainCarcassMetadata()
    {
        // Arrange
        string xmlFile = Path.Combine(Path.GetTempPath(), $"carcass-openapi-{Guid.NewGuid():N}.xml");
        await File.WriteAllTextAsync(
            xmlFile,
            """
            <?xml version="1.0"?>
            <doc>
              <members>
                <member name="M:Carcass.OpenApi.UnitTests.OpenApiContractTests.SampleGet(System.Guid)">
                  <summary>Gets a sample response.</summary>
                  <param name="id">The sample identifier.</param>
                  <response code="200">The sample response.</response>
                </member>
              </members>
            </doc>
            """
        );
        bool documentHookCalled = false;
        bool operationHookCalled = false;
        bool schemaHookCalled = false;
        try
        {
            await using WebApplication host = await StartHostAsync(
                xmlFile,
                options =>
                {
                    options.Documents =
                    [
                        new CarcassOpenApiDocumentOptions
                        {
                            Name = "v1",
                            Title = "Samples API",
                            Version = "1.0",
                            Description = "Sample document."
                        },
                        new CarcassOpenApiDocumentOptions
                        {
                            Name = "v2",
                            Title = "Samples API v2",
                            Version = "2.0"
                        }
                    ];
                    options.DocumentTransformers.Add((document, _, _) =>
                    {
                        documentHookCalled = true;
                        document.Info!.Title = $"{document.Info.Title} (transformed)";
                        return Task.CompletedTask;
                    });
                    options.OperationTransformers.Add((operation, _, _) =>
                    {
                        operationHookCalled = true;
                        operation.Description ??= "Hook description.";
                        return Task.CompletedTask;
                    });
                    options.SchemaTransformers.Add((schema, _, _) =>
                    {
                        schemaHookCalled = true;
                        return Task.CompletedTask;
                    });
                }
            );
            string address = GetAddress(host);
            using HttpClient client = new();

            // Act
            HttpResponseMessage response = await client.GetAsync($"{address}/openapi/v1.json");
            string json = await response.Content.ReadAsStringAsync();
            HttpResponseMessage v2Response = await client.GetAsync($"{address}/openapi/v2.json");
            string v2Json = await v2Response.Content.ReadAsStringAsync();
            HttpResponseMessage uiResponse = await client.GetAsync($"{address}/openapi/ui");
            string html = await uiResponse.Content.ReadAsStringAsync();
            using JsonDocument document = JsonDocument.Parse(json);
            using JsonDocument v2Document = JsonDocument.Parse(v2Json);

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            v2Response.StatusCode.ShouldBe(HttpStatusCode.OK);
            uiResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
            document.RootElement.GetProperty("openapi").GetString().ShouldStartWith("3.2");
            document.RootElement.GetProperty("info").GetProperty("title").GetString()
                .ShouldBe("Samples API (transformed)");
            document.RootElement.GetProperty("info").GetProperty("version").GetString().ShouldBe("1.0");
            document.RootElement.GetProperty("info").GetProperty("description").GetString()
                .ShouldBe("Sample document.");
            document.RootElement.GetProperty("components").GetProperty("securitySchemes")
                .TryGetProperty("Bearer", out _)
                .ShouldBeTrue();
            document.RootElement.GetProperty("paths").GetProperty("/api/items/{id}")
                .TryGetProperty("get", out JsonElement getOperation)
                .ShouldBeTrue();
            getOperation.GetProperty("summary").GetString().ShouldBe("Gets a sample response.");
            getOperation.GetProperty("parameters").EnumerateArray()
                .Any(parameter => parameter.GetProperty("name").GetString() == "X-Tenant-Id")
                .ShouldBeTrue();
            getOperation.GetProperty("parameters").EnumerateArray()
                .Any(parameter => parameter.GetProperty("name").GetString() == "X-Correlation-Id")
                .ShouldBeTrue();
            getOperation.GetProperty("responses").GetProperty("200").GetProperty("content")
                .TryGetProperty("application/json", out _).ShouldBeTrue();
            document.RootElement.GetProperty("paths").GetProperty("/api/items/legacy").GetProperty("get")
                .GetProperty("deprecated").GetBoolean().ShouldBeTrue();
            document.RootElement.GetProperty("components").GetProperty("schemas")
                .TryGetProperty("ResultOfSampleResponse", out _)
                .ShouldBeTrue();
            document.RootElement.GetProperty("components").GetProperty("schemas")
                .TryGetProperty("ValidationProblemDetails", out _)
                .ShouldBeTrue();
            document.RootElement.GetProperty("components").GetProperty("schemas")
                .TryGetProperty("DomainProblemDetails", out _)
                .ShouldBeTrue();
            getOperation.GetProperty("responses").GetProperty("400").GetProperty("content")
                .TryGetProperty("application/problem+json", out JsonElement validationContent)
                .ShouldBeTrue();
            validationContent.TryGetProperty("example", out _).ShouldBeTrue();
            getOperation.GetProperty("responses").GetProperty("409").GetProperty("content")
                .TryGetProperty("application/problem+json", out _)
                .ShouldBeTrue();
            getOperation.GetProperty("responses").GetProperty("422").GetProperty("content")
                .TryGetProperty("application/problem+json", out _)
                .ShouldBeTrue();
            v2Document.RootElement.GetProperty("info").GetProperty("title").GetString()
                .ShouldBe("Samples API v2 (transformed)");
            html.ShouldContain("/openapi/v1.json");
            html.ShouldContain("/openapi/v2.json");
            html.ShouldContain("Samples API");
            documentHookCalled.ShouldBeTrue();
            operationHookCalled.ShouldBeTrue();
            schemaHookCalled.ShouldBeTrue();
        }
        finally
        {
            if (File.Exists(xmlFile))
                File.Delete(xmlFile);
        }
    }

    private static async Task<WebApplication> StartHostAsync(
        string xmlFile,
        Action<CarcassOpenApiOptions> configure
    )
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddCarcassOpenApi(options =>
        {
            options.XmlDocumentationFiles = [xmlFile];
            configure(options);
        });
        WebApplication app = builder.Build();
        app.MapGet("/api/items/{id:guid}", SampleGet);
#pragma warning disable CS0618
        app.MapGet("/api/items/legacy", SampleLegacy);
#pragma warning restore CS0618
        app.UseCarcassOpenApi();
        app.UseCarcassOpenApiUi();
        await app.StartAsync();
        return app;
    }

    private static string GetAddress(WebApplication app)
    {
        IServer server = app.Services.GetRequiredService<IServer>();
        return server.Features.Get<IServerAddressesFeature>()!.Addresses.Single();
    }

    public sealed class SampleResponse
    {
        public string Name { get; init; } = string.Empty;
    }

    public sealed class OrderId
    {
        public Guid Value { get; init; }
    }

    public static Result<SampleResponse> SampleGet(Guid id) =>
        Result<SampleResponse>.Success(new SampleResponse { Name = id.ToString() });

    [Obsolete("Use the current endpoint.")]
    public static SampleResponse SampleLegacy() =>
        new() { Name = "legacy" };
}