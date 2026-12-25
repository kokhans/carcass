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

public sealed class AdditionalEnumerableExtensionsTests
{
    private static readonly int[] SingleValue = [1];

    [Fact]
    public void GivenNullOrEmptySequences_WhenInspecting_ThenShouldDetectEmptyState()
    {
        // When & Then
        ((IEnumerable<int>?) null).IsNullOrEmpty().ShouldBeTrue();
        Array.Empty<int>().IsNullOrEmpty().ShouldBeTrue();
        new List<int>().IsNullOrEmpty().ShouldBeTrue();
        SingleValue.IsNullOrEmpty().ShouldBeFalse();
    }

    [Fact]
    public void GivenSequenceWithNulls_WhenWhereNotNull_ThenShouldRemoveNulls()
    {
        // Given
        string?[] source = ["a", null, "b", null];

        // When & Then
        source.WhereNotNull().ToArray().ShouldBe(["a", "b"]);
        ((IEnumerable<string?>?) null).WhereNotNull().ShouldBeEmpty();
    }

    [Fact]
    public void GivenSequence_WhenCheckingContainsAny_ThenShouldMatchAnyValue()
    {
        // Given
        int[] source = [1, 2, 3];

        // When & Then
        source.ContainsAny(3, 4).ShouldBeTrue();
        source.ContainsAny(4, 5).ShouldBeFalse();
        source.ContainsAny().ShouldBeFalse();
        ((IEnumerable<int>?) null).ContainsAny(1).ShouldBeFalse();
    }

    [Fact]
    public void GivenSequence_WhenCheckingContainsAll_ThenShouldRequireEveryValue()
    {
        // Given
        int[] source = [1, 2, 3];

        // When & Then
        source.ContainsAll(1, 3).ShouldBeTrue();
        source.ContainsAll(1, 4).ShouldBeFalse();
        source.ContainsAll().ShouldBeTrue();
        ((IEnumerable<int>?) null).ContainsAll().ShouldBeFalse();
    }

    [Fact]
    public void GivenNullValues_WhenContainsAll_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => SingleValue.ContainsAll(null!));
    }

    [Fact]
    public void GivenSequence_WhenPartitioned_ThenShouldSplitMatchingAndNonMatchingValues()
    {
        // Given
        int[] source = [1, 2, 3, 4, 5];

        // When
        (IReadOnlyList<int> matching, IReadOnlyList<int> nonMatching) = source.Partition(value => value % 2 == 0);

        // Then
        matching.ToArray().ShouldBe([2, 4]);
        nonMatching.ToArray().ShouldBe([1, 3, 5]);
    }

    [Fact]
    public void GivenNullPartitionArguments_WhenPartitioned_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => ((IEnumerable<int>) null!).Partition(value => value > 0));
        Should.Throw<ArgumentNullException>(() => SingleValue.Partition(null!));
    }

    [Fact]
    public void GivenSequence_WhenFindingIndex_ThenShouldReturnIndexOrMinusOne()
    {
        // Given
        string[] source = ["alpha", "beta", "gamma"];

        // When & Then
        source.IndexOf("beta").ShouldBe(1);
        source.IndexOf("beta", StringComparer.OrdinalIgnoreCase).ShouldBe(1);
        source.IndexOf("missing").ShouldBe(-1);
    }

    [Fact]
    public void GivenNullSource_WhenFindingIndex_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => ((IEnumerable<string>) null!).IndexOf("alpha"));
    }

    [Fact]
    public async Task GivenSequence_WhenForEachAsync_ThenShouldExecuteInOrder()
    {
        // Given
        int[] source = [1, 2, 3];
        List<int> observed = [];

        // When
        await source.ForEachAsync(
            (item, _) =>
            {
                observed.Add(item);
                return Task.CompletedTask;
            }
        );

        // Then
        observed.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public async Task GivenCanceledToken_WhenForEachAsync_ThenShouldCancelBeforeExecutingAction()
    {
        // Given
        using CancellationTokenSource cancellationTokenSource = new();
        await cancellationTokenSource.CancelAsync();
        bool executed = false;

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(() =>
            SingleValue.ForEachAsync(
                (_, _) =>
                {
                    executed = true;
                    return Task.CompletedTask;
                },
                cancellationTokenSource.Token
            )
        );
        executed.ShouldBeFalse();
    }
}