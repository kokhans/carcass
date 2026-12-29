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

public sealed class DictionaryExtensionsTests
{
    [Fact]
    public void GivenExistingKey_WhenGetRequiredValue_ThenShouldReturnValue()
    {
        // Given
        IReadOnlyDictionary<string, int> dictionary = new Dictionary<string, int> { { "one", 1 } };

        // When
        int value = dictionary.GetRequiredValue("one");

        // Then
        value.ShouldBe(1);
    }

    [Fact]
    public void GivenMissingKey_WhenGetRequiredValue_ThenShouldThrow()
    {
        // Given
        IReadOnlyDictionary<string, int> dictionary = new Dictionary<string, int>();

        // Act & Assert
        KeyNotFoundException exception =
            Should.Throw<KeyNotFoundException>(() => dictionary.GetRequiredValue("missing"));
        exception.Message.ShouldContain("missing");
    }

    [Fact]
    public void GivenNullDictionary_WhenGetRequiredValue_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => ((IReadOnlyDictionary<string, int>) null!).GetRequiredValue("one"));
    }

    [Fact]
    public void GivenDictionary_WhenAddOrUpdate_ThenShouldAddOrReplaceValue()
    {
        // Given
        Dictionary<string, int> dictionary = new() { { "one", 1 } };

        // When
        dictionary.AddOrUpdate("one", 10);
        dictionary.AddOrUpdate("two", 2);

        // Then
        dictionary["one"].ShouldBe(10);
        dictionary["two"].ShouldBe(2);
    }

    [Fact]
    public void GivenDictionary_WhenRemoveWhere_ThenShouldRemoveMatchingEntriesAndReturnCount()
    {
        // Given
        Dictionary<string, int> dictionary = new() { { "one", 1 }, { "two", 2 }, { "three", 3 } };

        // When
        int removed = dictionary.RemoveWhere((_, value) => value >= 2);

        // Then
        removed.ShouldBe(2);
        dictionary.ShouldContainKeyAndValue("one", 1);
        dictionary.Count.ShouldBe(1);
    }

    [Fact]
    public void GivenNullPredicate_WhenRemoveWhere_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new Dictionary<string, int>().RemoveWhere(null!)
        );
    }
}