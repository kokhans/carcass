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

using Carcass.Core.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Extensions;

public sealed class ExtensionsSecondWaveTests
{
    [Fact]
    public void GivenStrings_WhenMatchingPrefixesSuffixesAndValues_ThenShouldReturnExpectedResults()
    {
        // Given
        const string value = "HelloWorld";

        // When & Then
        value.StartsWithAny("Hi", "Hello").ShouldBeTrue();
        value.StartsWithAny("Hi", "World").ShouldBeFalse();
        value.StartsWithAnyIgnoreCase("hello").ShouldBeTrue();
        value.EndsWithAny("World", "There").ShouldBeTrue();
        value.EndsWithAny("world").ShouldBeFalse();
        value.EndsWithAnyIgnoreCase("WORLD").ShouldBeTrue();
        value.EqualsAnyIgnoreCase("hello", "HELLOWORLD").ShouldBeTrue();
        value.ContainsAnyIgnoreCase("world", "none").ShouldBeTrue();
        value.ContainsAllIgnoreCase("HELLO", "world").ShouldBeTrue();
        value.ContainsAllIgnoreCase("HELLO", "none").ShouldBeFalse();
        Should.Throw<ArgumentNullException>(() => value.StartsWithAny(null!));
    }

    [Fact]
    public void GivenText_WhenCountingAndLocatingOccurrences_ThenShouldReturnExpectedResults()
    {
        // When & Then
        "aaaa".CountOccurrences("aa").ShouldBe(2);
        "Hello hello HELLO".CountOccurrences("hello", StringComparison.OrdinalIgnoreCase).ShouldBe(3);
        "aaaa".HasMultipleInstancesOf("aa").ShouldBeTrue();
        "abc".HasMultipleInstancesOf("a").ShouldBeFalse();
        "a-b-a-b".IndexOfOccurrence("a", 2).ShouldBe(4);
        "a-b-a".IndexOfOccurrence("x", 1).ShouldBe(-1);
        "a-b-a".IndexOfOccurrence("a", 3).ShouldBe(-1);
        Should.Throw<ArgumentOutOfRangeException>(() => "a".IndexOfOccurrence("a", 0));
        Should.Throw<ArgumentNullException>(() => "a".CountOccurrences(null!));
    }

    [Fact]
    public void GivenText_WhenReplacingFirstAndLastOccurrences_ThenShouldReturnExpectedResults()
    {
        // When & Then
        "a-b-a".ReplaceFirst("a", "x").ShouldBe("x-b-a");
        "a-b-a".ReplaceLast("a", "x").ShouldBe("a-b-x");
        "a-b-a".ReplaceFirst("missing", "x").ShouldBe("a-b-a");
        "a-b-a".ReplaceLast("missing", "x").ShouldBe("a-b-a");
        "a-b-a".ReplaceFirst(string.Empty, "x").ShouldBe("a-b-a");
        Should.Throw<ArgumentNullException>(() => "a".ReplaceFirst(null!, "x"));
    }

    [Fact]
    public void GivenText_WhenRemovingAndSelectingCharacterCategories_ThenShouldReturnExpectedResults()
    {
        // When & Then
        "a1b2c3".RemoveDigits().ShouldBe("abc");
        "a1b2c3".RemoveLetters().ShouldBe("123");
        "a1! b@2".RemoveSpecialCharacters().ShouldBe("a1 b2");
        "a1b2c3".OnlyDigits().ShouldBe("123");
        "a1b2c3".OnlyLetters().ShouldBe("abc");
        ((string?) null).RemoveDigits().ShouldBeNull();
        ((string?) null).OnlyLetters().ShouldBeNull();
    }

    [Fact]
    public void GivenText_WhenInspectingAsciiAndCase_ThenShouldReturnExpectedResults()
    {
        // When & Then
        "abc123".IsAscii().ShouldBeTrue();
        "café".IsAscii().ShouldBeFalse();
        ((string?) null).IsAscii().ShouldBeFalse();
        "ABC123".IsUpper().ShouldBeTrue();
        "Abc".IsUpper().ShouldBeFalse();
        "123".IsUpper().ShouldBeFalse();
        "abc123".IsLower().ShouldBeTrue();
        "Abc".IsLower().ShouldBeFalse();
        ((string?) null).IsUpper().ShouldBeFalse();
    }

    [Fact]
    public void GivenText_WhenConvertingDateTimeOffsetTimeSpanAndEnum_ThenShouldReturnParsedOrFallbackValues()
    {
        // When & Then
        DateTimeOffset offset = "2026-12-25T10:00:00+02:00".ToDateTimeOffset();
        offset.Year.ShouldBe(2026);
        offset.Hour.ShouldBe(10);
        offset.Offset.ShouldBe(TimeSpan.FromHours(2));
        "invalid".ToDateTimeOffset(DateTimeOffset.UnixEpoch).ShouldBe(DateTimeOffset.UnixEpoch);
        "01:30:00".ToTimeSpan().ShouldBe(TimeSpan.FromMinutes(90));
        "invalid".ToTimeSpan(TimeSpan.FromSeconds(5)).ShouldBe(TimeSpan.FromSeconds(5));
        "second".ToEnum(SampleEnum.First).ShouldBe(SampleEnum.Second);
        "invalid".ToEnum(SampleEnum.First).ShouldBe(SampleEnum.First);
    }

    [Fact]
    public void GivenNestedSequence_WhenFlattening_ThenShouldYieldAllElements()
    {
        // Given
        IEnumerable<IEnumerable<int>> source = [new[] {1, 2}, new[] {3, 4}];

        // When & Then
        source.Flatten().ToArray().ShouldBe([1, 2, 3, 4]);
        Should.Throw<ArgumentNullException>(() => ((IEnumerable<IEnumerable<int>>) null!).Flatten());
    }

    [Fact]
    public void GivenSequence_WhenFindingPredicateIndexesAndLastValues_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] source = [1, 2, 3, 4];

        // When & Then
        source.FirstIndexWhere(value => value > 2).ShouldBe(2);
        source.FirstIndexWhere(value => value > 10).ShouldBe(-1);
        source.LastIndexWhere(value => value % 2 == 0).ShouldBe(3);
        source.LastIndexWhere(value => value > 10).ShouldBe(-1);
        source.TryGetLast(out int last).ShouldBeTrue();
        last.ShouldBe(4);
        source.TryGetLast(value => value < 3, out int matching).ShouldBeTrue();
        matching.ShouldBe(2);
        source.TryGetSingle(value => value == 3, out int single).ShouldBeTrue();
        single.ShouldBe(3);
        source.TryGetSingle(value => value > 1, out int _).ShouldBeFalse();
        Array.Empty<int>().TryGetLast(out int missing).ShouldBeFalse();
        missing.ShouldBe(0);
    }

    [Fact]
    public void GivenSequence_WhenPaging_ThenShouldReturnRequestedPage()
    {
        // Given
        int[] source = [1, 2, 3, 4, 5];

        // When & Then
        source.Page(1, 2).ShouldBe([1, 2]);
        source.Page(2, 2).ShouldBe([3, 4]);
        source.Page(3, 2).ShouldBe([5]);
        source.Page(10, 2).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => source.Page(0, 2));
        Should.Throw<ArgumentOutOfRangeException>(() => source.Page(1, 0));
    }

    [Fact]
    public void GivenSequence_WhenSelectingTopBottomAndMode_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] source = [3, 1, 4, 1, 5];
        int[] frequent = [1, 2, 2, 3, 3, 3];

        // When & Then
        source.Top(3).ShouldBe([5, 4, 3]);
        source.Bottom(2).ShouldBe([1, 1]);
        source.Top(0).ShouldBeEmpty();
        frequent.Mode().ShouldBe(3);
        Array.Empty<int>().Mode().ShouldBe(0);
        Should.Throw<ArgumentOutOfRangeException>(() => source.Top(-1));
    }

    [Fact]
    public void GivenSequences_WhenFilteringConditionallyAndByMembership_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] source = [1, 1, 2, 3];
        int[] other = [2];
        int[] one = [1];
        int[] two = [2];

        // When & Then
        source.ExceptWithDuplicates(other).ShouldBe([1, 1, 3]);
        one.AppendIf(true, 2).ShouldBe([1, 2]);
        one.AppendIf(false, 2).ShouldBe([1]);
        one.PrependIf(true, 0).ShouldBe([0, 1]);
        one.PrependIf(false, 0).ShouldBe([1]);
        two.Cycle(3).ToArray().ShouldBe([2, 2, 2]);
        two.Cycle(0).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => two.Cycle(-1));
    }

    [Fact]
    public void GivenEnumerator_WhenConvertingToEnumerable_ThenShouldYieldElements()
    {
        // Given
        List<int> source = [1, 2, 3];
        List<int>.Enumerator enumerator = source.GetEnumerator();

        // When & Then
        enumerator.ToEnumerable().ToArray().ShouldBe([1, 2, 3]);
        enumerator.Dispose();
    }

    [Fact]
    public void GivenTemporalValues_WhenComparingPartsAndHours_ThenShouldReturnExpectedResults()
    {
        // Given
        DateTime first = new(2026, 2, 18, 10, 30, 45);
        DateTime second = new(2026, 2, 18, 18, 0, 0);
        DateTimeOffset offset = new(2026, 2, 18, 10, 30, 45, TimeSpan.FromHours(2));
        DateOnly date = new(2026, 5, 18);

        // When & Then
        first.IsSameDay(second).ShouldBeTrue();
        first.IsSameMonth(second).ShouldBeTrue();
        first.IsSameYear(second).ShouldBeTrue();
        first.StartOfHour().ShouldBe(new DateTime(2026, 2, 18, 10, 0, 0));
        first.EndOfHour().ShouldBe(new DateTime(2026, 2, 18, 10, 59, 59).AddTicks(9_999_999));
        offset.IsSameDay(new DateTimeOffset(2026, 2, 18, 1, 0, 0, TimeSpan.Zero)).ShouldBeTrue();
        offset.StartOfHour().ShouldBe(new DateTimeOffset(2026, 2, 18, 10, 0, 0, TimeSpan.FromHours(2)));
        offset.EndOfHour().Hour.ShouldBe(10);
        date.IsSameMonth(new DateOnly(2026, 5, 1)).ShouldBeTrue();
        date.IsSameYear(new DateOnly(2026, 12, 1)).ShouldBeTrue();
        date.StartOfQuarter().ShouldBe(new DateOnly(2026, 4, 1));
        date.EndOfQuarter().ShouldBe(new DateOnly(2026, 6, 30));
    }

    [Fact]
    public void GivenStatisticalSequences_WhenCalculatingProductsAndSquares_ThenShouldReturnExpectedResults()
    {
        // Given
        int[] integers = [2, 3, 4];
        long[] longs = [2L, 3L, 4L];
        double[] doubles = [1d, 2d, 3d];
        decimal[] decimals = [1m, 2m, 3m];

        // When & Then
        integers.Product().ShouldBe(24);
        longs.Product().ShouldBe(24L);
        doubles.Product().ShouldBe(6d);
        decimals.Product().ShouldBe(6m);
        doubles.SumOfSquares().ShouldBe(14d);
        decimals.SumOfSquares().ShouldBe(14m);
        Array.Empty<int>().Product().ShouldBe(1);
    }

    [Fact]
    public void GivenDictionary_WhenUpdatingInspectingAndEnumerating_ThenShouldReturnExpectedResults()
    {
        // Given
        Dictionary<string, int> dictionary = new() {{"a", 1}};
        List<string> observed = [];

        // When
        int updated = dictionary.AddOrUpdate("a", existing => existing + 5);
        int created = dictionary.AddOrUpdate("b", existing => existing + 2);
        dictionary.ForEach((key, value) => observed.Add($"{key}={value}"));

        // Then
        updated.ShouldBe(6);
        created.ShouldBe(2);
        dictionary.ContainsValue(6).ShouldBeTrue();
        dictionary.ContainsValue(99).ShouldBeFalse();
        observed.ShouldBe(["a=6", "b=2"]);
    }

    [Fact]
    public void GivenTypes_WhenInspectingTaskCollectionDictionaryAndAttribute_ThenShouldReturnExpectedResults()
    {
        // When & Then
        typeof(Task).IsTask().ShouldBeTrue();
        typeof(Task<int>).IsTask().ShouldBeTrue();
        typeof(int).IsTask().ShouldBeFalse();
        typeof(List<int>).IsCollection().ShouldBeTrue();
        typeof(string).IsCollection().ShouldBeFalse();
        typeof(Dictionary<string, int>).IsDictionary().ShouldBeTrue();
        typeof(List<int>).IsDictionary().ShouldBeFalse();
        typeof(ObsoleteAttribute).IsAttribute().ShouldBeTrue();
        typeof(int).IsAttribute().ShouldBeFalse();
        typeof(List<int>).GetGenericTypeDefinitionOrSelf().ShouldBe(typeof(List<>));
        typeof(int).GetGenericTypeDefinitionOrSelf().ShouldBe(typeof(int));
    }

    [Fact]
    public void GivenObjects_WhenInspectingNullAndWrapping_ThenShouldReturnExpectedResults()
    {
        // Given
        object? missing = null;
        object present = new();
        bool nullActionCalled = false;

        // When & Then
        missing.IfNull(() => nullActionCalled = true);
        present.IfNull(() => nullActionCalled = false);
        nullActionCalled.ShouldBeTrue();
        missing.IfNull(() => "created", "existing").ShouldBe("created");
        present.IfNull(() => "created", "existing").ShouldBe("existing");
        present.ToSingleArray().ShouldBe([present]);
    }

    private enum SampleEnum
    {
        First,
        Second
    }
}