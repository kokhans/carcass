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

using Carcass.Multitenancy.Core.Accessors;
using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Scopes.Abstracts;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Multitenancy;

public sealed class TenantAccessorTests
{
    [Fact]
    public void GivenNoScope_WhenAccessorQueries_ThenShouldReturnNull()
    {
        // Arrange
        TenantAccessor<TestTenant> accessor = new();

        // Act & Assert
        accessor.TryGetTenant().ShouldBeNull();
        accessor.TryGetTenantId().ShouldBeNull();
    }

    [Fact]
    public void GivenNestedScopes_WhenDisposed_ThenShouldRestorePreviousTenant()
    {
        // Arrange
        TenantAccessor<TestTenant> accessor = new();
        TestTenant outerTenant = new("outer");
        TestTenant innerTenant = new("inner");

        // Act & Assert
        using (ITenantScope outerScope = accessor.BeginScope(outerTenant))
        {
            accessor.TryGetTenant().ShouldBeSameAs(outerTenant);
            accessor.TryGetTenantId().ShouldBe("outer");

            using (ITenantScope innerScope = accessor.BeginScope(innerTenant))
            {
                accessor.TryGetTenant().ShouldBeSameAs(innerTenant);
                accessor.TryGetTenantId().ShouldBe("inner");
            }

            accessor.TryGetTenant().ShouldBeSameAs(outerTenant);
        }

        accessor.TryGetTenant().ShouldBeNull();
    }

    [Fact]
    public async Task GivenTenantScopes_WhenScopesRunConcurrently_ThenShouldIsolateTenants()
    {
        // Arrange
        TenantAccessor<TestTenant> accessor = new();
        TestTenant firstTenant = new("first");
        TestTenant secondTenant = new("second");
        TaskCompletionSource firstEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource secondEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        Task<string?> firstTask = RunTenantAsync(accessor, firstTenant, firstEntered, release.Task);
        Task<string?> secondTask = RunTenantAsync(accessor, secondTenant, secondEntered, release.Task);

        await firstEntered.Task;
        await secondEntered.Task;
        release.SetResult();
        string?[] observedIds = await Task.WhenAll(firstTask, secondTask);

        // Assert
        observedIds.ShouldBe(["first", "second"]);
        accessor.TryGetTenant().ShouldBeNull();
    }

    [Fact]
    public void GivenEmptyTenantId_WhenScopeBegins_ThenShouldThrowArgumentException()
    {
        // Arrange
        TenantAccessor<TestTenant> accessor = new();
        TestTenant tenant = new(" ");

        // Act & Assert
        Should.Throw<ArgumentException>(() => accessor.BeginScope(tenant));
    }

    private static async Task<string?> RunTenantAsync(
        TenantAccessor<TestTenant> accessor,
        TestTenant tenant,
        TaskCompletionSource entered,
        Task release
    )
    {
        using ITenantScope scope = accessor.BeginScope(tenant);
        entered.SetResult();
        await release;
        return accessor.TryGetTenantId();
    }

    private sealed class TestTenant(string id) : ITenant
    {
        public string Id { get; } = id;

        public string Name => Id;

        public bool IsActive => true;

        public IReadOnlyDictionary<string, object?> Metadata { get; } = new Dictionary<string, object?>();
    }
}