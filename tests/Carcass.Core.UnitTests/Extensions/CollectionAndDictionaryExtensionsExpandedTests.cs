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
using Carcass.Core.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Extensions;

public sealed class CollectionAndDictionaryExtensionsExpandedTests
{
    [Fact]
    public void GivenCollection_WhenAddingAndRemovingRanges_ThenShouldUpdateContents()
    {
        // Given
        List<int> collection = [1, 2];
        int[] items = [3, 4];

        // When
        collection.AddRange(items);
        bool added = collection.AddIf(true, 5);
        bool skipped = collection.AddIf(false, 6);
        bool duplicate = collection.AddIfNotContains(5);
        int removed = collection.RemoveRange([2, 4]);
        int removedByPredicate = collection.RemoveAll(value => value >= 5);

        // Then
        added.ShouldBeTrue();
        skipped.ShouldBeFalse();
        duplicate.ShouldBeFalse();
        removed.ShouldBe(2);
        removedByPredicate.ShouldBe(1);
        collection.ShouldBe([1, 3]);
    }

    [Fact]
    public void GivenCollection_WhenClearingAndReplacing_ThenShouldContainReplacementItems()
    {
        // Given
        List<string> collection = ["old"];

        // When
        collection.ClearAndAddRange(["new", "values"]);

        // Then
        collection.ShouldBe(["new", "values"]);
    }

    [Fact]
    public void GivenCollection_WhenClearingAndReplacingWithItself_ThenShouldKeepItems()
    {
        // Given
        List<int> collection = [1, 2, 3];

        // When
        collection.ClearAndAddRange(collection);

        // Then
        collection.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public void GivenList_WhenMutatingInSpecificPositions_ThenShouldUpdateList()
    {
        // Given
        List<int> list = [1, 3, 5];

        // When
        list.InsertFirst(0);
        int insertedIndex = list.InsertSorted(4);
        bool removedLast = list.RemoveLast();
        int replaced = list.ReplaceAll(3, 30);
        list.Swap(0, 1);
        list.RemoveAtFast(1);

        // Then
        insertedIndex.ShouldBe(3);
        removedLast.ShouldBeTrue();
        replaced.ShouldBe(1);
        list.Count.ShouldBeGreaterThan(0);
        list.ShouldNotContain(3);
    }

    [Fact]
    public void GivenEmptyList_WhenRemovingLast_ThenShouldReturnFalse()
    {
        // Given
        List<int> list = [];

        // When & Then
        list.RemoveLast().ShouldBeFalse();
    }

    [Fact]
    public void GivenInvalidIndexes_WhenSwappingOrRemoving_ThenShouldThrow()
    {
        // Given
        List<int> list = [1, 2];

        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => list.Swap(-1, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => list.Swap(0, 2));
        Should.Throw<ArgumentOutOfRangeException>(() => list.RemoveAtFast(2));
    }

    [Fact]
    public void GivenList_WhenSelectingRandomItem_ThenShouldReturnElementOrDefault()
    {
        // Given
        List<int> list = [1, 2, 3];
        Random random = new(10);

        // When & Then
        list.GetRandomItem(random).ShouldBeOneOf(1, 2, 3);
        new List<int>().GetRandomItem().ShouldBe(0);
    }

    [Fact]
    public void GivenQueue_WhenEnqueueingAndDequeueingWhile_ThenShouldProcessExpectedElements()
    {
        // Given
        Queue<int> queue = new();

        // When
        queue.EnqueueRange([1, 2, 3, 4]);
        IReadOnlyList<int> dequeued = queue.DequeueWhile(value => value < 3);

        // Then
        dequeued.ShouldBe([1, 2]);
        queue.Count.ShouldBe(2);
    }

    [Fact]
    public void GivenStack_WhenPushingAndPoppingWhile_ThenShouldProcessExpectedElements()
    {
        // Given
        Stack<int> stack = new();

        // When
        stack.PushRange([1, 2, 3]);
        IReadOnlyList<int> popped = stack.PopWhile(value => value > 1);

        // Then
        popped.ShouldBe([3, 2]);
        stack.Count.ShouldBe(1);
    }

    [Fact]
    public void GivenObservableCollection_WhenAddingRange_ThenShouldAddAllItems()
    {
        // Given
        ObservableCollection<int> collection = [];
        int[] items = [1, 2, 3];

        // When
        collection.AddRange(items);

        // Then
        collection.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public void GivenDictionary_WhenGettingOrCreating_ThenShouldReuseOrAddValue()
    {
        // Given
        Dictionary<string, List<int>> dictionary = new();

        // When
        List<int> first = dictionary.GetOrCreate("a", _ => [1]);
        List<int> second = dictionary.GetOrCreate("a", _ => [2]);

        // Then
        first.ShouldBe(second);
        dictionary.Count.ShouldBe(1);
    }

    [Fact]
    public void GivenDictionary_WhenIncrementingValues_ThenShouldUpdateCounters()
    {
        // Given
        Dictionary<string, int> ints = new();
        Dictionary<string, long> longs = new();

        // When & Then
        ints.Increment("a").ShouldBe(1);
        ints.Increment("a", 4).ShouldBe(5);
        longs.Increment("a").ShouldBe(1L);
        longs.Increment("a", 10L).ShouldBe(11L);
    }

    [Fact]
    public void GivenDictionary_WhenRemovingKeysAndMerging_ThenShouldReturnUpdatedEntries()
    {
        // Given
        Dictionary<string, int> target = new() { { "a", 1 }, { "b", 2 } };
        Dictionary<string, int> source = new() { { "b", 20 }, { "c", 3 } };

        // When
        int removed = target.RemoveKeys(["a"]);
        IDictionary<string, int> merged = target.Merge(source);
        IDictionary<string, int> mergedWithoutOverwrite = target.Merge(source, false);

        // Then
        removed.ShouldBe(1);
        merged["b"].ShouldBe(20);
        merged["c"].ShouldBe(3);
        mergedWithoutOverwrite["b"].ShouldBe(20);
    }

    [Fact]
    public void GivenDictionaries_WhenComparing_ThenShouldDetectSameKeysAndEntries()
    {
        // Given
        Dictionary<string, string> left = new() { { "a", "one" }, { "b", "two" } };
        Dictionary<string, string> same = new() { { "a", "ONE" }, { "b", "TWO" } };
        Dictionary<string, string> different = new() { { "a", "one" }, { "c", "three" } };

        // When & Then
        left.ContainsSameKeys(same).ShouldBeTrue();
        left.ContainsSameKeys(different).ShouldBeFalse();
        left.DictionaryEquals(same, StringComparer.OrdinalIgnoreCase).ShouldBeTrue();
        left.DictionaryEquals(same).ShouldBeFalse();
    }

    [Fact]
    public void GivenDictionary_WhenInverting_ThenShouldMapValuesToKeys()
    {
        // Given
        Dictionary<string, int> source = new() { { "a", 1 }, { "b", 2 } };

        // When
        Dictionary<int, string> inverted = source.Invert();

        // Then
        inverted[1].ShouldBe("a");
        inverted[2].ShouldBe("b");
    }

    [Fact]
    public void GivenPairs_WhenConvertingToReadOnlyDictionary_ThenShouldHandleDuplicateKeys()
    {
        // Given
        KeyValuePair<string, int>[] pairs = [new("a", 1), new("a", 2), new("b", 3)];

        // When & Then
        pairs.ToReadOnlyDictionary(overwriteDuplicates: true)["a"].ShouldBe(2);
        Should.Throw<ArgumentException>(() => pairs.ToReadOnlyDictionary());
    }
}