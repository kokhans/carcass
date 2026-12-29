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
using Carcass.Metadata.Accessors.AdHoc;
using Carcass.Metadata.Options;
using Carcass.Metadata.Stores;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace Carcass.Metadata.UnitTests;

public sealed class AdHocMetadataAccessorTests
{
    [Fact]
    public async Task GivenConflictingMetadata_WhenReplaceWithAdHoc_ThenShouldUseAdHocValue()
    {
        // Arrange
        InMemoryMetadataStore store = new();
        await store.AddOrUpdateMetadataAsync("a", 1);
        await store.AddOrUpdateMetadataAsync("b", 2);
        AdHocMetadataAccessor accessor = CreateAccessor(store, AdHocMetadataResolutionStrategy.ReplaceWithAdHoc);
        accessor.WithAdHocMetadata("b", 3).WithAdHocMetadata("c", 4);

        // Act
        ReadOnlyDictionary<string, object?> result = await accessor.GetMetadataAsync();
        ReadOnlyDictionary<string, object?> secondResult = await accessor.GetMetadataAsync();

        // Assert
        result["a"].ShouldBe(1);
        result["b"].ShouldBe(3);
        result["c"].ShouldBe(4);
        secondResult["b"].ShouldBe(3);
        secondResult.Count.ShouldBe(3);
    }

    [Fact]
    public async Task GivenConflictingMetadata_WhenLeavePersisted_ThenShouldKeepPersistedValueWithoutMutatingAdHoc()
    {
        // Arrange
        InMemoryMetadataStore store = new();
        await store.AddOrUpdateMetadataAsync("b", 2);
        AdHocMetadataAccessor accessor = CreateAccessor(store, AdHocMetadataResolutionStrategy.LeavePersisted);
        accessor.WithAdHocMetadata("b", 3);

        // Act
        ReadOnlyDictionary<string, object?> first = await accessor.GetMetadataAsync();
        ReadOnlyDictionary<string, object?> second = await accessor.GetMetadataAsync();

        // Assert
        first["b"].ShouldBe(2);
        second["b"].ShouldBe(2);
    }

    [Fact]
    public async Task GivenConflictingMetadata_WhenThrowsException_ThenShouldThrowConsistently()
    {
        // Arrange
        InMemoryMetadataStore store = new();
        await store.AddOrUpdateMetadataAsync("b", 2);
        AdHocMetadataAccessor accessor = CreateAccessor(store, AdHocMetadataResolutionStrategy.ThrowsException);
        accessor.WithAdHocMetadata("b", 3);

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(() => accessor.GetMetadataAsync());
        await Should.ThrowAsync<InvalidOperationException>(() => accessor.GetMetadataAsync());
    }

    [Fact]
    public async Task GivenExistingKey_WhenWithAdHocMetadata_ThenShouldUpdateValue()
    {
        // Arrange
        InMemoryMetadataStore store = new();
        AdHocMetadataAccessor accessor = CreateAccessor(store, AdHocMetadataResolutionStrategy.ReplaceWithAdHoc);

        // Act
        accessor.WithAdHocMetadata("key", 1).WithAdHocMetadata("key", 2);

        // Assert
        (await accessor.GetMetadataAsync())["key"].ShouldBe(2);
    }

    [Fact]
    public async Task GivenMetadataChangedAfterRead_WhenReadAgain_ThenShouldReturnFreshSnapshot()
    {
        // Arrange
        InMemoryMetadataStore store = new();
        await store.AddOrUpdateMetadataAsync("a", 1);
        AdHocMetadataAccessor accessor = CreateAccessor(store, AdHocMetadataResolutionStrategy.ReplaceWithAdHoc);
        ReadOnlyDictionary<string, object?> first = await accessor.GetMetadataAsync();

        // Act
        await store.AddOrUpdateMetadataAsync("b", 2);
        accessor.WithAdHocMetadata("c", 3);
        ReadOnlyDictionary<string, object?> second = await accessor.GetMetadataAsync();

        // Assert
        first.Count.ShouldBe(1);
        second.Count.ShouldBe(3);
    }

    private static AdHocMetadataAccessor CreateAccessor(
        InMemoryMetadataStore store,
        AdHocMetadataResolutionStrategy strategy
    ) => new(Microsoft.Extensions.Options.Options.Create(new AdHocMetadataAccessorOptions { ResolutionStrategy = strategy }), store);
}