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

using Carcass.Multitenancy.AspNetCore.Middlewares;
using Carcass.Multitenancy.Core.Exceptions;
using Carcass.Multitenancy.Core.Options;
using Carcass.Multitenancy.Core.Providers;
using Carcass.Multitenancy.Core.Providers.Abstracts;
using Carcass.Multitenancy.Core.ResolutionStrategies.Abstracts;
using Carcass.Multitenancy.Core.Stores.Abstracts;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using Testing = Carcass.Testing;

namespace Carcass.Multitenancy.AspNetCore.UnitTests;

public sealed class TenantResolutionStrictnessTests
{
    [Fact]
    public async Task GivenConflictingStrategies_WhenRejectConflictingTenantsEnabled_ThenShouldThrow()
    {
        // Arrange
        TenantProvider<Testing.TestTenant> provider = new(
            [
                new StaticStrategy("tenant-a"),
                new StaticStrategy("tenant-b")
            ],
            new SingleTenantStore(),
            new TenantResolutionOptions { RejectConflictingTenants = true }
        );

        // Act & Assert
        TenantResolutionException exception =
            await Should.ThrowAsync<TenantResolutionException>(() => provider.GetTenantAsync());
        exception.Message.ShouldContain("tenant-a");
        exception.Message.ShouldContain("tenant-b");
    }

    [Fact]
    public async Task GivenNoResolvedTenant_WhenRequireTenantEnabled_ThenShouldThrow()
    {
        // Arrange
        TenantProvider<Testing.TestTenant> provider = new(
            [new StaticStrategy(null)],
            new SingleTenantStore(),
            new TenantResolutionOptions { RequireTenant = true }
        );

        // Act & Assert
        await Should.ThrowAsync<TenantResolutionException>(() => provider.GetTenantAsync());
    }

    [Fact]
    public async Task GivenInactiveTenant_WhenRequireTenantEnabled_ThenShouldThrow()
    {
        // Arrange
        TenantProvider<Testing.TestTenant> provider = new(
            [new StaticStrategy("tenant-a")],
            new SingleTenantStore { IsActive = false },
            new TenantResolutionOptions { RequireTenant = true }
        );

        // Act & Assert
        await Should.ThrowAsync<TenantResolutionException>(() => provider.GetTenantAsync());
    }

    [Fact]
    public async Task GivenMissingTenant_WhenMiddlewareRequiresTenant_ThenShouldWriteProblemAndNotContinue()
    {
        // Arrange
        DefaultHttpContext context = CreateContext();
        bool continued = false;
        TenantMiddleware<Testing.TestTenant> middleware = new(
            _ =>
            {
                continued = true;
                return Task.CompletedTask;
            },
            new TenantResolutionOptions { RequireTenant = true }
        );
        TenantProvider<Testing.TestTenant> provider = new(
            new StaticStrategy(null),
            new SingleTenantStore()
        );
        Carcass.Multitenancy.Core.Accessors.TenantAccessor<Testing.TestTenant> accessor = new();

        // Act
        await middleware.InvokeAsync(context, provider, accessor);
        context.Response.Body.Position = 0;
        string body = await new StreamReader(context.Response.Body).ReadToEndAsync();

        // Assert
        continued.ShouldBeFalse();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        body.ShouldContain("Tenant is required");
        accessor.TryGetTenant().ShouldBeNull();
    }

    [Fact]
    public async Task GivenProviderResolutionFailure_WhenMiddlewareInvokes_ThenShouldWriteProblemDetails()
    {
        // Arrange
        DefaultHttpContext context = CreateContext();
        bool continued = false;
        TenantMiddleware<Testing.TestTenant> middleware = new(
            _ =>
            {
                continued = true;
                return Task.CompletedTask;
            }
        );
        TenantProvider<Testing.TestTenant> provider = new(
            [new StaticStrategy("tenant-a"), new StaticStrategy("tenant-b")],
            new SingleTenantStore(),
            new TenantResolutionOptions { RejectConflictingTenants = true }
        );
        Carcass.Multitenancy.Core.Accessors.TenantAccessor<Testing.TestTenant> accessor = new();

        // Act
        await middleware.InvokeAsync(context, provider, accessor);
        context.Response.Body.Position = 0;
        string body = await new StreamReader(context.Response.Body).ReadToEndAsync();

        // Assert
        continued.ShouldBeFalse();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        body.ShouldContain("Tenant resolution failed");
    }

    [Fact]
    public async Task GivenRequestHeaderAndMiddleware_WhenInvoked_ThenShouldRunBeforeNextAndRestoreScope()
    {
        // Arrange
        DefaultHttpContext context = CreateContext();
        context.Request.Headers["X-Tenant-Id"] = "tenant-a";
        TenantProvider<Testing.TestTenant> provider = new(new StaticStrategy("tenant-a"), new SingleTenantStore());
        Carcass.Multitenancy.Core.Accessors.TenantAccessor<Testing.TestTenant> accessor = new();
        bool continued = false;
        TenantMiddleware<Testing.TestTenant> middleware = new(
            _ =>
            {
                continued = true;
                accessor.TryGetTenantId().ShouldBe("tenant-a");
                return Task.CompletedTask;
            }
        );

        // Act
        await middleware.InvokeAsync(context, provider, accessor);

        // Assert
        continued.ShouldBeTrue();
        accessor.TryGetTenantId().ShouldBeNull();
    }

    private static DefaultHttpContext CreateContext()
    {
        DefaultHttpContext context = new();
        context.Response.Body = new MemoryStream();
        ServiceCollection services = new();
        services.AddOptions();
        context.RequestServices = services.BuildServiceProvider();
        return context;
    }

    private sealed class StaticStrategy(string? tenantId) : ITenantResolutionStrategy
    {
        public Task<string?> GetTenantIdAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(tenantId);
    }

    private sealed class SingleTenantStore : ITenantStore<Testing.TestTenant>
    {
        public bool IsActive { get; init; } = true;

        public Task<Testing.TestTenant?> LoadTenantAsync(string tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Testing.TestTenant?>(new Testing.TestTenant(tenantId, IsActive));

        public Task SaveTenantAsync(Testing.TestTenant tenant, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}