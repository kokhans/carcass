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

using System.Collections.ObjectModel;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Metadata.Stores;
using Carcass.Metadata.Validation;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Metadata;

public sealed class MetadataStoreTests
{
    [Fact]
    public async Task GivenValidationLimits_WhenMetadataExceedsLimits_ThenShouldThrowArgumentException()
    {
        // Arrange
        InMemoryMetadataStore store = new(
            new MetadataValidator(new Carcass.Metadata.Options.MetadataValidationOptions
            {
                MaxKeyLength = 5,
                MaxStringValueLength = 3
            }),
            null
        );

        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(() => store.AddOrUpdateMetadataAsync("toolong", 1));
        await Should.ThrowAsync<ArgumentException>(() => store.AddOrUpdateMetadataAsync("ok", "long"));
        await store.AddOrUpdateMetadataAsync("ok", "abc");
        (await store.GetMetadataAsync())["ok"].ShouldBe("abc");
    }

    [Fact]
    public async Task GivenTenantAccessor_WhenMetadataStored_ThenShouldIsolateTenantsAndGlobalScope()
    {
        // Arrange
        MutableTenantIdAccessor tenantAccessor = new(null);
        InMemoryMetadataStore store = new(null, tenantAccessor);

        await store.AddOrUpdateMetadataAsync("shared", "global");

        tenantAccessor.TenantId = "tenant-a";
        await store.AddOrUpdateMetadataAsync("key", "a");

        tenantAccessor.TenantId = "tenant-b";
        await store.AddOrUpdateMetadataAsync("key", "b");

        // Act & Assert
        (await store.GetMetadataAsync())["key"].ShouldBe("b");
        tenantAccessor.TenantId = "tenant-a";
        (await store.GetMetadataAsync())["key"].ShouldBe("a");
        tenantAccessor.TenantId = null;
        ReadOnlyDictionary<string, object?> global = await store.GetMetadataAsync();
        global["shared"].ShouldBe("global");
        global.ContainsKey("key").ShouldBeFalse();
    }

    [Fact]
    public async Task GivenMetadataStoreRegisteredInDi_WhenResolved_ThenShouldUseRegisteredTenantAccessor()
    {
        // Arrange
        MutableTenantIdAccessor tenantAccessor = new("tenant-di");
        ServiceCollection services = new();
        services.AddSingleton<ITenantIdAccessor>(tenantAccessor);
        services.AddCarcassInMemoryMetadataStore();
        using ServiceProvider provider = services.BuildServiceProvider();
        Carcass.Metadata.Stores.Abstracts.IMetadataStore store =
            provider.GetRequiredService<Carcass.Metadata.Stores.Abstracts.IMetadataStore>();

        // Act
        await store.AddOrUpdateMetadataAsync("key", "value");

        // Assert
        (await store.GetMetadataAsync())["key"].ShouldBe("value");
        tenantAccessor.TenantId = null;
        (await store.GetMetadataAsync()).ContainsKey("key").ShouldBeFalse();
    }

    private sealed class MutableTenantIdAccessor(string? tenantId) : ITenantIdAccessor
    {
        public string? TenantId { get; set; } = tenantId;

        public string? TryGetTenantId() => TenantId;
    }
}