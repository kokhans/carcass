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
using Carcass.Core.Json.Providers.Abstracts;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Json;

#pragma warning disable CA2263
public sealed class SystemTextJsonProviderTests
{
    [Fact]
    public async Task GivenSystemTextJsonProvider_WhenUsingTryAndStreamApis_ThenShouldHandleValuesAndInvalidInput()
    {
        // Arrange
        SystemTextJsonProvider provider = new(new JsonSerializerOptions());

        // Act & Assert
        provider.Serialize(42).ShouldBe("42");
        provider.Deserialize<int>("42").ShouldBe(42);
        provider.TryDeserialize<int>("not-json").ShouldBe(0);
        provider.TryDeserialize("not-json", out int invalidValue).ShouldBeFalse();
        invalidValue.ShouldBe(0);
        provider.TryDeserialize("{not-json", typeof(TestPayload)).ShouldBeNull();
        provider.TryDeserialize("{\"Name\":\"json\"}", typeof(TestPayload))
            .ShouldBeOfType<TestPayload>()
            .Name.ShouldBe("json");

        using MemoryStream stream = new();
        await provider.SerializeAsync(new TestPayload { Name = "stream" }, stream);
        stream.Position = 0;
        TestPayload? roundTripped = await provider.TryDeserializeAsync<TestPayload>(stream);
        roundTripped.ShouldNotBeNull();
        roundTripped.Name.ShouldBe("stream");
    }

    [Fact]
    public void GivenNullObjects_WhenSerialize_ThenShouldThrowArgumentNullException()
    {
        // Arrange
        SystemTextJsonProvider jsonProvider = new(new JsonSerializerOptions());

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => jsonProvider.Serialize<TestPayload>(null!));
    }

    [Fact]
    public void GivenServiceCollection_WhenAddingSystemTextJsonProvider_ThenShouldResolveSerializationProvider()
    {
        // Arrange
        ServiceCollection services = new();

        // Act
        services.AddCarcassSystemTextJsonProvider();
        using ServiceProvider serviceProvider = services.BuildServiceProvider();

        // Assert
        serviceProvider.GetService<ISerializationProvider>().ShouldBeOfType<SystemTextJsonProvider>();
        serviceProvider.GetService<ISystemTextJsonProvider>().ShouldBeOfType<SystemTextJsonProvider>();
    }

    private sealed class TestPayload
    {
        public string Name { get; set; } = string.Empty;
    }
}