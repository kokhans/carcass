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

using Carcass.Metadata.Stores.Abstracts;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Carcass.Multitenancy.Core.Stores;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Metadata.UnitTests;

public sealed class MetadataTenantAwarenessTests
{
    [Fact]
    public async Task GivenAmbientTenantScopes_WhenUsingDiMetadataStore_ThenShouldIsolateTenantMetadata()
    {
        // Arrange
        ServiceCollection services = new();
        services
            .AddCarcassMultitenancy<Testing.TestTenant>()
            .WithTenantStore<InMemoryTenantStore<Testing.TestTenant>>();
        services.AddCarcassMultitenancyAspNetCore<Testing.TestTenant>();
        services.AddCarcassInMemoryMetadataStore();
        using ServiceProvider provider = services.BuildServiceProvider();
        IMetadataStore store = provider.GetRequiredService<IMetadataStore>();
        ITenantScopeFactory<Testing.TestTenant> scopeFactory =
            provider.GetRequiredService<ITenantScopeFactory<Testing.TestTenant>>();

        // Act
        using (scopeFactory.BeginScope(new Testing.TestTenant("tenant-a")))
            await store.AddOrUpdateMetadataAsync("key", "a");
        using (scopeFactory.BeginScope(new Testing.TestTenant("tenant-b")))
            await store.AddOrUpdateMetadataAsync("key", "b");

        // Assert
        using (scopeFactory.BeginScope(new Testing.TestTenant("tenant-a")))
            (await store.GetMetadataAsync())["key"].ShouldBe("a");
        using (scopeFactory.BeginScope(new Testing.TestTenant("tenant-b")))
            (await store.GetMetadataAsync())["key"].ShouldBe("b");
        (await store.GetMetadataAsync()).ContainsKey("key").ShouldBeFalse();
    }

    [Fact]
    public async Task GivenAdHocMetadataRegistration_WhenResolvedInScope_ThenShouldBeScopedAndReadStore()
    {
        // Arrange
        ServiceCollection services = new();
        services
            .AddCarcassMultitenancy<Testing.TestTenant>()
            .WithTenantStore<InMemoryTenantStore<Testing.TestTenant>>();
        services.AddCarcassInMemoryMetadataStore();
        services.AddCarcassAdHocMetadataAccessor();
        using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);

        // Act
        using IServiceScope scope = provider.CreateScope();
        Carcass.Metadata.Accessors.AdHoc.Abstracts.IAdHocMetadataAccessor accessor =
            scope.ServiceProvider.GetRequiredService<Carcass.Metadata.Accessors.AdHoc.Abstracts.IAdHocMetadataAccessor>();

        // Assert
        accessor.WithAdHocMetadata("key", "value");
        (await accessor.GetMetadataAsync())["key"].ShouldBe("value");
        services.Single(descriptor =>
                descriptor.ServiceType == typeof(Carcass.Metadata.Accessors.AdHoc.Abstracts.IAdHocMetadataAccessor))
            .Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }
}