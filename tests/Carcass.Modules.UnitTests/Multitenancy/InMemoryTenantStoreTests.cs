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

using Carcass.Multitenancy.Core.Entities.Abstracts;
using Carcass.Multitenancy.Core.Stores;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Multitenancy;

public sealed class InMemoryTenantStoreTests
{
    [Fact]
    public async Task GivenSavedTenants_WhenLoadById_ThenShouldReturnMatchingTenant()
    {
        // Arrange
        InMemoryTenantStore<TestTenant> store = new();
        TestTenant first = new("first");
        TestTenant second = new("second");

        // Act
        await store.SaveTenantAsync(first);
        await store.SaveTenantAsync(second);
        TestTenant? firstLoaded = await store.LoadTenantAsync("first");
        TestTenant? secondLoaded = await store.LoadTenantAsync("second");
        TestTenant? missingLoaded = await store.LoadTenantAsync("missing");

        // Assert
        firstLoaded.ShouldBeSameAs(first);
        secondLoaded.ShouldBeSameAs(second);
        missingLoaded.ShouldBeNull();
    }

    [Fact]
    public async Task GivenExistingTenant_WhenSaveSameId_ThenShouldUpdateInsteadOfDuplicating()
    {
        // Arrange
        InMemoryTenantStore<TestTenant> store = new();
        TestTenant original = new("tenant", "original");
        TestTenant updated = new("tenant", "updated");
        await store.SaveTenantAsync(original);

        // Act
        await store.SaveTenantAsync(updated);

        // Assert
        TestTenant? loaded = await store.LoadTenantAsync("tenant");
        loaded.ShouldBeSameAs(updated);
    }

    [Fact]
    public async Task GivenCanceledToken_WhenOperationsCalled_ThenShouldThrowOperationCanceled()
    {
        // Arrange
        InMemoryTenantStore<TestTenant> store = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(() => store.LoadTenantAsync("tenant", cts.Token));
        await Should.ThrowAsync<OperationCanceledException>(() =>
            store.SaveTenantAsync(new TestTenant("tenant"), cts.Token)
        );
    }

    private sealed class TestTenant : ITenant
    {
        public TestTenant(string id, string? name = null)
        {
            Id = id;
            Name = name ?? id;
        }

        public string Id { get; }

        public string Name { get; }

        public bool IsActive => true;

        public IReadOnlyDictionary<string, object?> Metadata { get; } = new Dictionary<string, object?>();
    }
}