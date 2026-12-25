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

using System.ComponentModel.DataAnnotations;
using Carcass.Multitenancy.Core.Accessors.Abstracts;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Extensions;
using Carcass.Multitenancy.Core.Options.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Multitenancy;

public sealed class TenantOptionsAndBackgroundTests
{
    [Fact]
    public void GivenConfiguration_WhenTenantOptionsResolved_ThenShouldReturnIndependentValues()
    {
        // Arrange
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Tenancy:tenant-a:Name"] = "Alpha",
                ["Tenancy:tenant-a:RetryCount"] = "3",
                ["Tenancy:tenant-b:Name"] = "Beta",
                ["Tenancy:tenant-b:RetryCount"] = "5"
            })
            .Build();
        ServiceCollection services = new();
        services
            .AddCarcassMultitenancy<TestTenant>()
            .WithTenantOptions<TenantSettings>(configuration, "Tenancy");

        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        ITenantOptions<TenantSettings> tenantOptions =
            serviceProvider.GetRequiredService<ITenantOptions<TenantSettings>>();

        // Act
        TenantSettings alpha = tenantOptions.Get("tenant-a");
        TenantSettings beta = tenantOptions.Get("tenant-b");

        // Assert
        alpha.Name.ShouldBe("Alpha");
        alpha.RetryCount.ShouldBe(3);
        beta.Name.ShouldBe("Beta");
        beta.RetryCount.ShouldBe(5);
        ReferenceEquals(alpha, beta).ShouldBeFalse();
    }

    [Fact]
    public void GivenInvalidConfiguration_WhenTenantOptionsResolved_ThenShouldThrowWithDetails()
    {
        // Arrange
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Tenancy:tenant-a:Name"] = "Alpha",
                ["Tenancy:tenant-a:RetryCount"] = "-1"
            })
            .Build();
        ServiceCollection services = new();
        services
            .AddCarcassMultitenancy<TestTenant>()
            .WithTenantOptions<TenantSettings>(configuration, "Tenancy");

        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        ITenantOptions<TenantSettings> tenantOptions =
            serviceProvider.GetRequiredService<ITenantOptions<TenantSettings>>();

        // Act & Assert
        InvalidOperationException exception =
            Should.Throw<InvalidOperationException>(() => tenantOptions.Get("tenant-a"));
        exception.Message.ShouldContain("TenantSettings");
        exception.Message.ShouldContain("tenant-a");
        exception.Message.ShouldContain("RetryCount");
    }

    [Fact]
    public void GivenMissingSection_WhenTenantOptionsResolved_ThenShouldThrowWithTenantId()
    {
        // Arrange
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();
        ServiceCollection services = new();
        services
            .AddCarcassMultitenancy<TestTenant>()
            .WithTenantOptions<TenantSettings>(configuration, "Tenancy");

        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        ITenantOptions<TenantSettings> tenantOptions =
            serviceProvider.GetRequiredService<ITenantOptions<TenantSettings>>();

        // Act & Assert
        InvalidOperationException exception =
            Should.Throw<InvalidOperationException>(() => tenantOptions.Get("missing"));
        exception.Message.ShouldContain("missing");
    }

    [Fact]
    public async Task GivenBackgroundJob_WhenTenantScopeHelperRuns_ThenShouldResolveTenantWithoutLeakingAfterCompletion()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddCarcassMultitenancy<TestTenant>();
        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        ITenantScopeFactory<TestTenant> scopeFactory = serviceProvider.GetRequiredService<ITenantScopeFactory<TestTenant>>();
        ITenantAccessor<TestTenant> accessor = serviceProvider.GetRequiredService<ITenantAccessor<TestTenant>>();
        TestTenant tenant = new("tenant-a", "Tenant A", true, new Dictionary<string, object?>());

        // Act
        string? observedTenantId = null;
        await scopeFactory.RunAsync(
            tenant,
            async () =>
            {
                await Task.Yield();
                observedTenantId = accessor.TryGetTenant()?.Id;
            }
        );

        // Assert
        observedTenantId.ShouldBe("tenant-a");
        accessor.TryGetTenant().ShouldBeNull();
        accessor.TryGetTenantId().ShouldBeNull();
    }

    [Fact]
    public async Task GivenBackgroundJob_WhenTenantScopeHelperRunsWithResult_ThenShouldResolveTenantAndReturnResult()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddCarcassMultitenancy<TestTenant>();
        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        ITenantScopeFactory<TestTenant> scopeFactory = serviceProvider.GetRequiredService<ITenantScopeFactory<TestTenant>>();
        ITenantAccessor<TestTenant> accessor = serviceProvider.GetRequiredService<ITenantAccessor<TestTenant>>();
        TestTenant tenant = new("tenant-a", "Tenant A", true, new Dictionary<string, object?>());

        // Act
        string? observedTenantId = await scopeFactory.RunAsync(
            tenant,
            async () =>
            {
                await Task.Yield();
                return accessor.TryGetTenant()?.Id;
            }
        );

        // Assert
        observedTenantId.ShouldBe("tenant-a");
        accessor.TryGetTenant().ShouldBeNull();
    }

    [Fact]
    public async Task GivenConcurrentBackgroundJobs_WhenTenantScopesRun_ThenShouldIsolateTenantState()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddCarcassMultitenancy<TestTenant>();
        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        ITenantScopeFactory<TestTenant> scopeFactory = serviceProvider.GetRequiredService<ITenantScopeFactory<TestTenant>>();
        ITenantAccessor<TestTenant> accessor = serviceProvider.GetRequiredService<ITenantAccessor<TestTenant>>();
        TaskCompletionSource firstStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource firstCanFinish = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource secondStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        Task first = scopeFactory.RunAsync(
            new TestTenant("tenant-a", "Tenant A", true, new Dictionary<string, object?>()),
            async () =>
            {
                firstStarted.SetResult();
                await firstCanFinish.Task;
                accessor.TryGetTenantId().ShouldBe("tenant-a");
            }
        );
        await firstStarted.Task;
        accessor.TryGetTenantId().ShouldBeNull();

        Task second = scopeFactory.RunAsync(
            new TestTenant("tenant-b", "Tenant B", true, new Dictionary<string, object?>()),
            async () =>
            {
                secondStarted.SetResult();
                await Task.Yield();
                accessor.TryGetTenantId().ShouldBe("tenant-b");
            }
        );
        await secondStarted.Task;
        firstCanFinish.SetResult();

        await Task.WhenAll(first, second);

        // Assert
        accessor.TryGetTenantId().ShouldBeNull();
    }

    private sealed class TenantSettings
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Range(0, 10)]
        public int RetryCount { get; set; }
    }

    private sealed class TestTenant : ITenant
    {
        public TestTenant(
            string id,
            string name,
            bool isActive,
            IReadOnlyDictionary<string, object?> metadata
        )
        {
            Id = id;
            Name = name;
            IsActive = isActive;
            Metadata = metadata;
        }

        public string Id { get; }

        public string Name { get; }

        public bool IsActive { get; }

        public IReadOnlyDictionary<string, object?> Metadata { get; }
    }
}