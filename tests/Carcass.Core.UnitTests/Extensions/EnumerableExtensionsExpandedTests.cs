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

public sealed class EnumerableExtensionsExpandedTests
{
    [Fact]
    public void GivenSequences_WhenInspectingState_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] source = [1, 2, 3];
        int[] single = [1];
        int[] empty = [];

        int[] duplicates = [1, 1, 2, 2];
        int[] repeated = [1, 2, 2, 3, 3, 3];

        // When & Then
        ((IEnumerable<int>?) null).AsEmptyIfNull().ShouldBeEmpty();
        source.AsEmptyIfNull().ShouldBe(source);
        source.HasItems().ShouldBeTrue();
        empty.HasItems().ShouldBeFalse();
        source.None().ShouldBeFalse();
        empty.None().ShouldBeTrue();
        source.None(value => value > 5).ShouldBeTrue();
        source.None(value => value == 2).ShouldBeFalse();
        single.IsSingle().ShouldBeTrue();
        source.IsSingle().ShouldBeFalse();
        source.CountOf(3).ShouldBeTrue();
        source.CountOf(2).ShouldBeFalse();
        source.CountDistinct().ShouldBe(3);
        duplicates.CountDistinct().ShouldBe(2);
        repeated.HasDuplicates().ShouldBeTrue();
        source.HasDuplicates().ShouldBeFalse();
    }

    [Fact]
    public void GivenDuplicates_WhenCollecting_ThenShouldReturnOrderedDuplicates()
    {
        // Given
        int[] source = [1, 2, 1, 3, 2, 1];
        int[] unique = [1, 2, 3];

        // When & Then
        source.GetDuplicates().ToArray().ShouldBe([1, 2]);
        unique.GetDuplicates().ShouldBeEmpty();
    }

    [Fact]
    public void GivenNegativeCountOrNullArgs_WhenInspecting_ThenShouldThrow()
    {
        // Given
        int[] source = [1, 2];

        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => source.CountOf(-1));
        Should.Throw<ArgumentNullException>(() => ((IEnumerable<int>) null!).None());
        Should.Throw<ArgumentNullException>(() => source.None(null!));
    }

    [Fact]
    public void GivenSequences_WhenFilteringConditionallyAndByIndex_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] source = [1, 2, 3, 4];
        Func<int, bool> predicate = value => value > 2;

        // When & Then
        source.WhereIf(false, predicate).ShouldBe(source);
        source.WhereIf(true, predicate).ToArray().ShouldBe([3, 4]);
        source.WhereIndex((index, value) => index % 2 == 0 && value > 0).ToArray().ShouldBe([1, 3]);
        source.WhereNot(value => value % 2 == 0).ToArray().ShouldBe([1, 3]);
        source.TakeEvery(2).ToArray().ShouldBe([1, 3]);
        source.TakeUntil(value => value == 3).ToArray().ShouldBe([1, 2, 3]);
        source.SkipUntil(value => value == 3).ToArray().ShouldBe([3, 4]);
    }

    [Fact]
    public void GivenNullFilterArguments_WhenFiltering_ThenShouldThrow()
    {
        // Given
        int[] source = [1, 2];

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => source.WhereIf(true, null!));
        Should.Throw<ArgumentNullException>(() => source.WhereIndex(null!));
        Should.Throw<ArgumentOutOfRangeException>(() => source.TakeEvery(0));
    }

    [Fact]
    public void GivenSequenceWithNulls_WhenFilteringNotNull_ThenShouldHandleReferenceAndNullableValues()
    {
        // Given
        string?[] strings = ["a", null, "b"];
        int?[] numbers = [1, null, 2];

        // When & Then
        strings.WhereNotNull().ToArray().ShouldBe(["a", "b"]);
        numbers.WhereNotNull().ToArray().ShouldBe([1, 2]);
    }

    [Fact]
    public void GivenSequence_WhenSlicingAndSearchingIndexes_ThenShouldReturnExpectedResults()
    {
        // Given
        string[] source = ["a", "b", "c", "b"];

        // When & Then
        source.Slice(1, 3).ToArray().ShouldBe(["b", "c"]);
        source.Slice(2).ToArray().ShouldBe(["c", "b"]);
        source.Slice(3, 1).ShouldBeEmpty();
        source.LastIndexOf("b").ShouldBe(3);
        source.LastIndexOf("missing").ShouldBe(-1);
        source.IndicesOf("b").ToArray().ShouldBe([1, 3]);
    }

    [Fact]
    public void GivenInvalidSliceArguments_WhenSlicing_ThenShouldThrow()
    {
        // Given
        int[] source = [1, 2];

        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => source.Slice(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => source.Slice(0, -1));
    }

    [Fact]
    public void GivenSequence_WhenShuffling_ThenShouldPreserveElements()
    {
        // Given
        int[] source = [1, 2, 3, 4, 5];
        Random random = new(42);

        // When
        IReadOnlyList<int> shuffled = source.Shuffle(random);
        IReadOnlyList<int> selected = source.RandomElements(3, random);

        // Then
        shuffled.OrderBy(value => value).ToArray().ShouldBe(source);
        selected.Count.ShouldBe(3);
        selected.Distinct().Count().ShouldBe(3);
        selected.All(source.Contains).ShouldBeTrue();
    }

    [Fact]
    public void GivenEmptyOrInvalidRandomSelection_WhenSelecting_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] source = [1, 2];

        // Act & Assert
        source.RandomElements(0).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => source.RandomElements(-1));
    }

    [Fact]
    public void GivenSequence_WhenCheckingSortedAndAggregating_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] sorted = [1, 2, 3];
        int[] unsorted = [3, 1, 2];
        int[] empty = [];

        // When & Then
        sorted.IsSorted().ShouldBeTrue();
        unsorted.IsSorted().ShouldBeFalse();
        empty.IsSorted().ShouldBeTrue();
        sorted.AggregateOrDefault((left, right) => left + right).ShouldBe(6);
        empty.AggregateOrDefault((left, right) => left + right, 10).ShouldBe(10);
    }

    [Fact]
    public void GivenRows_WhenTransposing_ThenShouldReturnColumns()
    {
        // Given
        int[][] rows = [[1, 2, 3], [4, 5, 6]];

        // When
        IReadOnlyList<IReadOnlyList<int>> columns = rows.Transpose();

        // Then
        columns.Count.ShouldBe(3);
        columns[0].ToArray().ShouldBe([1, 4]);
        columns[1].ToArray().ShouldBe([2, 5]);
        columns[2].ToArray().ShouldBe([3, 6]);
    }

    [Fact]
    public void GivenSequence_WhenInterspersing_ThenShouldPlaceSeparatorBetweenElements()
    {
        // Given
        int[] source = [1, 2, 3];

        // When & Then
        source.Intersperse(0).ToArray().ShouldBe([1, 0, 2, 0, 3]);
        Array.Empty<int>().Intersperse(0).ShouldBeEmpty();
    }

    [Fact]
    public void GivenSequence_WhenExecutingForEach_ThenShouldExecuteForEachElement()
    {
        // Given
        int[] source = [1, 2, 3];
        List<int> values = [];
        List<string> indexed = [];

        // When
        source.ForEach(values.Add);
        source.ForEach((index, value) => indexed.Add($"{index}:{value}"));

        // Then
        values.ShouldBe([1, 2, 3]);
        indexed.ShouldBe(["0:1", "1:2", "2:3"]);
    }

    [Fact]
    public async Task GivenTaskAction_WhenExecutingForEachAsync_ThenShouldExecuteInOrder()
    {
        // Given
        int[] source = [1, 2, 3];
        List<int> observed = [];

        // When
        await source.ForEachAsync(value =>
        {
            observed.Add(value);
            return Task.CompletedTask;
        });

        // Then
        observed.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public void GivenSequence_WhenTryingToGetFirstAndSingle_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] many = [1, 2];
        int[] single = [1];
        int[] empty = [];

        // When & Then
        many.TryGetFirst(out int first).ShouldBeTrue();
        first.ShouldBe(1);
        many.TryGetFirst(value => value > 1, out int matching).ShouldBeTrue();
        matching.ShouldBe(2);
        empty.TryGetFirst(out int missing).ShouldBeFalse();
        missing.ShouldBe(0);
        single.TryGetSingle(out int only).ShouldBeTrue();
        only.ShouldBe(1);
        many.TryGetSingle(out int _).ShouldBeFalse();
    }

    [Fact]
    public void GivenSequence_WhenConvertingCollections_ThenShouldReturnExpectedContainers()
    {
        // Given
        int[] source = [1, 2, 3];

        // When
        Queue<int> queue = source.ToQueue();
        Stack<int> stack = source.ToStack();
        LinkedList<int> linked = source.ToLinkedList();
        ObservableCollection<int> observable = source.ToObservableCollection();
        ReadOnlyCollection<int> readOnly = source.ToReadOnlyCollection();

        // Then
        queue.Dequeue().ShouldBe(1);
        stack.Pop().ShouldBe(3);
        linked.Count.ShouldBe(3);
        observable.ShouldBe([1, 2, 3]);
        readOnly.ShouldBe([1, 2, 3]);
        source.ToDelimitedString("|").ShouldBe("1|2|3");
    }

    [Fact]
    public void GivenGroupings_WhenConvertingToDictionary_ThenShouldReturnGroupedLists()
    {
        // Given
        string[] source = ["a", "b", "cc"];
        IEnumerable<IGrouping<int, string>> groupings = source.GroupBy(value => value.Length);

        // When
        Dictionary<int, List<string>> dictionary = groupings.ToDictionary();

        // Then
        dictionary[1].ShouldBe(["a", "b"]);
        dictionary[2].ShouldBe(["cc"]);
    }
}