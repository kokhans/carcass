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

using System.Text.Json;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests;

public sealed class ShortGuidTests
{
    [Fact]
    public void GivenGuid_WhenConvertedToShortGuidAndBack_ThenShouldPreserveGuid()
    {
        // Arrange
        Guid expected = Guid.Parse("59d7b262-a31a-4e2a-9532-51cde45df7bc");

        // Act
        ShortGuid shortGuid = new(expected);
        Guid actual = shortGuid;
        ShortGuid parsed = new(shortGuid.Value);

        // Assert
        actual.ShouldBe(expected);
        parsed.ShouldBe(shortGuid);
        parsed.Guid.ShouldBe(expected);
    }

    [Fact]
    public void GivenDefaultShortGuid_WhenValueAccessed_ThenShouldReturnCanonicalEmptyValue()
    {
        // Arrange
        ShortGuid value = default;

        // Act & Assert
        value.Guid.ShouldBe(Guid.Empty);
        value.Value.ShouldBe(ShortGuid.Encode(Guid.Empty));
        value.ToString().ShouldBe(ShortGuid.Encode(Guid.Empty));
    }

    [Fact]
    public void GivenInvalidEncodedValues_WhenDecodeOrTryParse_ThenShouldFailSafely()
    {
        // Act & Assert
        Should.Throw<FormatException>(() => ShortGuid.Decode("short"));
        Should.Throw<FormatException>(() => ShortGuid.Decode("!!!!!!!!!!!!!!!!!!!!!!"));
        ShortGuid.TryParse("short", out ShortGuid parsed).ShouldBeFalse();
        parsed.ShouldBe(default);
        ShortGuid.TryParse(null, out ShortGuid nullParsed).ShouldBeFalse();
        nullParsed.ShouldBe(default);
    }

    [Fact]
    public void GivenShortGuid_WhenSerializedWithSystemTextJson_ThenShouldRoundTrip()
    {
        // Arrange
        ShortGuid expected = new(Guid.Parse("59d7b262-a31a-4e2a-9532-51cde45df7bc"));

        // Act
        string json = JsonSerializer.Serialize(expected);
        ShortGuid actual = JsonSerializer.Deserialize<ShortGuid>(json);

        // Assert
        json.ShouldBe($"\"{expected.Value}\"");
        actual.ShouldBe(expected);
    }

    [Fact]
    public void GivenInvalidJson_WhenDeserializingShortGuid_ThenShouldThrowJsonException()
    {
        // Act & Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<ShortGuid>("\"invalid\""));
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<ShortGuid>("123"));
    }

    [Fact]
    public void GivenEqualShortGuids_WhenUsingOperatorsAndObjectEquals_ThenShouldCompareByGuid()
    {
        // Arrange
        Guid guid = Guid.NewGuid();
        ShortGuid left = new(guid);
        ShortGuid right = new(guid);
        ShortGuid other = ShortGuid.NewGuid();

        // Act & Assert
        (left == right).ShouldBeTrue();
        (left != other).ShouldBeTrue();
        left.Equals((object) guid).ShouldBeTrue();
        left.Equals((object) right.Value).ShouldBeTrue();
        left.Equals((object) "invalid").ShouldBeFalse();
    }
}