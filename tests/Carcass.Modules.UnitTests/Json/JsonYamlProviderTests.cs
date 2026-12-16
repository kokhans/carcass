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

using System.Text;
using System.Text.Json;
using Carcass.Json.SystemTextJson.Providers;
using Carcass.Yaml.YamlDotNet.Providers;
using Shouldly;
using Xunit;
using YamlDotNet.Serialization;

namespace Carcass.Modules.UnitTests.Json;

#pragma warning disable CA2263
public sealed class JsonYamlProviderTests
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
        provider.TryDeserialize<int>("not-json", out int invalidValue).ShouldBeFalse();
        invalidValue.ShouldBe(0);
        provider.TryDeserialize("{not-json", typeof(TestPayload)).ShouldBeNull();
        provider.TryDeserialize("{\"Name\":\"json\"}", typeof(TestPayload))
            .ShouldBeOfType<TestPayload>()
            .Name.ShouldBe("json");

        using MemoryStream stream = new();
        await provider.SerializeAsync(new TestPayload {Name = "stream"}, stream);
        stream.Position = 0;
        TestPayload? roundTripped = await provider.TryDeserializeAsync<TestPayload>(stream);
        roundTripped.ShouldNotBeNull();
        roundTripped.Name.ShouldBe("stream");
    }

    [Fact]
    public async Task GivenYamlProvider_WhenUsingTryAndStreamApis_ThenShouldHandleValuesAndInvalidInput()
    {
        // Arrange
        YamlDotNetProvider provider = new(
            new SerializerBuilder().Build(),
            new DeserializerBuilder().Build()
        );

        // Act & Assert
        provider.TryDeserialize<TestPayload>("invalid: [yaml").ShouldBeNull();
        provider.TryDeserialize<TestPayload>("invalid: [yaml", out TestPayload? invalidValue).ShouldBeFalse();
        invalidValue.ShouldBeNull();
        TestPayload? parsed = provider.TryDeserialize<TestPayload>("Name: yaml");
        parsed.ShouldNotBeNull();
        parsed.Name.ShouldBe("yaml");

        using MemoryStream stream = new(Encoding.UTF8.GetBytes("Name: async-yaml"));
        TestPayload? asyncParsed = await provider.TryDeserializeAsync<TestPayload>(stream);
        asyncParsed.ShouldNotBeNull();
        asyncParsed.Name.ShouldBe("async-yaml");

        using MemoryStream destination = new();
        await provider.SerializeAsync(new TestPayload {Name = "written"}, destination);
        destination.Position = 0;
        TestPayload? roundTripped = await provider.TryDeserializeAsync<TestPayload>(destination);
        roundTripped.ShouldNotBeNull();
        roundTripped.Name.ShouldBe("written");
    }

    [Fact]
    public void GivenNullObjects_WhenSerialize_ThenShouldThrowArgumentNullException()
    {
        // Arrange
        SystemTextJsonProvider jsonProvider = new(new JsonSerializerOptions());
        YamlDotNetProvider yamlProvider = new(
            new SerializerBuilder().Build(),
            new DeserializerBuilder().Build()
        );

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => jsonProvider.Serialize<TestPayload>(null!));
        Should.Throw<ArgumentNullException>(() => yamlProvider.Serialize<TestPayload>(null!));
    }

    private sealed class TestPayload
    {
        public string Name { get; set; } = string.Empty;
    }
}
