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

using System.Security.Claims;
using Carcass.Core.Accessors.TenantId.Abstracts;
using Carcass.Multitenancy.AspNetCore.Extensions;
using Carcass.Multitenancy.AspNetCore.Features;
using Carcass.Multitenancy.AspNetCore.Middlewares;
using Carcass.Multitenancy.AspNetCore.ResolutionStrategies;
using Carcass.Multitenancy.Core.Accessors;
using Carcass.Multitenancy.Core.Accessors.Abstracts;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Providers;
using Carcass.Multitenancy.Core.Providers.Abstracts;
using Carcass.Multitenancy.Core.ResolutionStrategies;
using Carcass.Multitenancy.Core.ResolutionStrategies.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Carcass.Multitenancy.Core.Stores;
using Carcass.Multitenancy.Core.Stores.Abstracts;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Carcass.Multitenancy.AspNetCore.UnitTests;

public sealed class TenantResolutionTests
{
    [Fact]
    public async Task GivenRequestHeader_WhenHeaderStrategyResolves_ThenShouldReturnTenantId()
    {
        // Arrange
        DefaultHttpContext httpContext = new();
        httpContext.Request.Headers["X-Tenant-Id"] = "tenant-header";
        HttpContextAccessor accessor = new() { HttpContext = httpContext };
        HeaderTenantResolutionStrategy strategy = new(accessor);

        // Act
        string? tenantId = await strategy.GetTenantIdAsync();

        // Assert
        tenantId.ShouldBe("tenant-header");
    }

    [Fact]
    public async Task GivenRequestPath_WhenPathStrategyResolves_ThenShouldReturnTenantId()
    {
        // Arrange
        DefaultHttpContext httpContext = new();
        httpContext.Request.Path = "/tenants/tenant-path/orders";
        HttpContextAccessor accessor = new() { HttpContext = httpContext };
        PathTenantResolutionStrategy strategy = new(accessor);

        // Act
        string? tenantId = await strategy.GetTenantIdAsync();

        // Assert
        tenantId.ShouldBe("tenant-path");
    }

    [Fact]
    public async Task GivenUserClaim_WhenClaimStrategyResolves_ThenShouldReturnTenantId()
    {
        // Arrange
        DefaultHttpContext httpContext = new();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("tenant", "tenant-claim")]));
        HttpContextAccessor accessor = new() { HttpContext = httpContext };
        ClaimTenantResolutionStrategy strategy = new(accessor, "tenant");

        // Act
        string? tenantId = await strategy.GetTenantIdAsync();

        // Assert
        tenantId.ShouldBe("tenant-claim");
    }

    [Fact]
    public async Task GivenMultipleStrategies_WhenCompositeResolves_ThenShouldReturnFirstNonEmptyValue()
    {
        // Arrange
        CompositeTenantResolutionStrategy composite = new(
            [
                new StaticTenantResolutionStrategy(null),
                new StaticTenantResolutionStrategy("tenant-1"),
                new StaticTenantResolutionStrategy("tenant-2")
            ]
        );

        // Act
        string? tenantId = await composite.GetTenantIdAsync();

        // Assert
        tenantId.ShouldBe("tenant-1");
    }

    [Fact]
    public void GivenEmptyStrategies_WhenCompositeCreated_ThenShouldThrowArgumentException()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(() => new CompositeTenantResolutionStrategy([]));
    }

    [Fact]
    public async Task GivenStrategiesInOrder_WhenTenantProviderResolves_ThenShouldLoadFirstResolvedTenant()
    {
        // Arrange
        RecordingTenantStore store = new();
        TenantProvider<TestTenant> provider = new(
            [
                new StaticTenantResolutionStrategy(null),
                new StaticTenantResolutionStrategy("second")
            ],
            store
        );

        // Act
        TestTenant? tenant = await provider.GetTenantAsync();

        // Assert
        tenant.ShouldNotBeNull();
        tenant.Id.ShouldBe("second");
        store.LastLoadedTenantId.ShouldBe("second");
    }

    [Fact]
    public async Task GivenInactiveTenant_WhenTenantProviderResolves_ThenShouldReturnNull()
    {
        // Arrange
        RecordingTenantStore store = new() { IsActive = false };
        TenantProvider<TestTenant> provider = new(new StaticTenantResolutionStrategy("inactive"), store);

        // Act
        TestTenant? tenant = await provider.GetTenantAsync();

        // Assert
        tenant.ShouldBeNull();
    }

    [Fact]
    public async Task GivenTenantResolver_WhenTenantMiddlewareInvoked_ThenShouldSetFeatureAndAmbientTenant()
    {
        // Arrange
        using CancellationTokenSource cts = new();
        DefaultHttpContext httpContext = new()
        {
            RequestAborted = cts.Token
        };
        TestTenant expected = new("tenant-middleware");
        RecordingTenantProvider provider = new(expected);
        TenantAccessor<TestTenant> accessor = new();
        TestTenant? observedTenant = null;
        TenantMiddleware<TestTenant> middleware = new(context =>
        {
            observedTenant = accessor.TryGetTenant();
            return Task.CompletedTask;
        });

        // Act
        await middleware.InvokeAsync(httpContext, provider, accessor);

        // Assert
        provider.ObservedCancellationToken.ShouldBe(cts.Token);
        observedTenant.ShouldBeSameAs(expected);
        httpContext.GetTenant<TestTenant>().ShouldBeSameAs(expected);
        httpContext.Features.Get<TenantFeature<TestTenant>>()?.Tenant.ShouldBeSameAs(expected);
        accessor.TryGetTenant().ShouldBeNull();
    }

    [Fact]
    public async Task GivenExistingTenantFeature_WhenTenantMiddlewareInvoked_ThenShouldSkipProvider()
    {
        // Arrange
        DefaultHttpContext httpContext = new();
        TestTenant expected = new("tenant-feature");
        httpContext.Features.Set(new TenantFeature<TestTenant> { Tenant = expected });
        RecordingTenantProvider provider = new(new TestTenant("unused"));
        TenantAccessor<TestTenant> accessor = new();
        TenantMiddleware<TestTenant> middleware = new(_ => Task.CompletedTask);

        // Act
        await middleware.InvokeAsync(httpContext, provider, accessor);

        // Assert
        provider.CallCount.ShouldBe(0);
        httpContext.GetTenant<TestTenant>().ShouldBeSameAs(expected);
        accessor.TryGetTenant().ShouldBeNull();
    }

    [Fact]
    public async Task
        GivenMultitenancyRegistrations_WhenResolved_ThenProviderShouldBeTransientAndAccessorsShareContext()
    {
        // Arrange
        ServiceCollection services = new();
        services
            .AddCarcassMultitenancyAspNetCore<TestTenant>()
            .WithTenantResolutionStrategy<HeaderTenantResolutionStrategy>()
            .WithTenantResolutionStrategy<PathTenantResolutionStrategy>()
            .WithTenantStore<InMemoryTenantStore<TestTenant>>();
        using ServiceProvider provider = services.BuildServiceProvider();

        // Act
        ITenantResolutionStrategy[] strategies = provider.GetServices<ITenantResolutionStrategy>().ToArray();
        TenantProvider<TestTenant> first = provider.GetRequiredService<TenantProvider<TestTenant>>();
        TenantProvider<TestTenant> second = provider.GetRequiredService<TenantProvider<TestTenant>>();
        ITenantAccessor<TestTenant> accessor = provider.GetRequiredService<ITenantAccessor<TestTenant>>();
        ITenantScopeFactory<TestTenant> scopeFactory = provider.GetRequiredService<ITenantScopeFactory<TestTenant>>();
        ITenantIdAccessor tenantIdAccessor = provider.GetRequiredService<ITenantIdAccessor>();

        // Assert
        strategies.Length.ShouldBe(2);
        first.ShouldNotBeSameAs(second);
        scopeFactory.ShouldBeSameAs(accessor);
        tenantIdAccessor.ShouldBeSameAs(accessor);
    }

    private sealed class StaticTenantResolutionStrategy(string? tenantId) : ITenantResolutionStrategy
    {
        public Task<string?> GetTenantIdAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(tenantId);
    }

    private sealed class RecordingTenantStore : ITenantStore<TestTenant>
    {
        public bool IsActive { get; init; } = true;

        public string? LastLoadedTenantId { get; private set; }

        public Task<TestTenant?> LoadTenantAsync(string tenantId, CancellationToken cancellationToken = default)
        {
            LastLoadedTenantId = tenantId;
            return Task.FromResult<TestTenant?>(new TestTenant(tenantId, IsActive));
        }

        public Task SaveTenantAsync(TestTenant tenant, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class RecordingTenantProvider(TestTenant? tenant) : ITenantProvider<TestTenant>
    {
        public int CallCount { get; private set; }

        public CancellationToken ObservedCancellationToken { get; private set; }

        public Task<TestTenant?> GetTenantAsync(CancellationToken cancellationToken = default)
        {
            CallCount++;
            ObservedCancellationToken = cancellationToken;
            return Task.FromResult(tenant);
        }
    }

    private sealed class TestTenant : ITenant
    {
        public TestTenant(string id, bool isActive = true)
        {
            Id = id;
            Name = id;
            IsActive = isActive;
        }

        public string Id { get; }

        public string Name { get; }

        public bool IsActive { get; }

        public IReadOnlyDictionary<string, object?> Metadata { get; } = new Dictionary<string, object?>();
    }
}