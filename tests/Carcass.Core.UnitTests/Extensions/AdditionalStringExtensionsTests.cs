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

public sealed class AdditionalStringExtensionsTests
{
    [Fact]
    public void GivenWhiteSpace_WhenNullIfWhiteSpace_ThenShouldReturnNull()
    {
        // Given
        const string value = "   ";

        // When
        string? actual = value.NullIfWhiteSpace();

        // Then
        actual.ShouldBeNull();
    }

    [Theory]
    [InlineData("alpha", "ALPHA", true)]
    [InlineData("alpha", "beta", false)]
    [InlineData(null, null, true)]
    [InlineData("alpha", null, false)]
    public void GivenTwoStrings_WhenEqualsIgnoreCase_ThenShouldCompareIgnoringCase(
        string? left,
        string? right,
        bool expected
    )
    {
        // When
        bool actual = left.EqualsIgnoreCase(right);

        // Then
        actual.ShouldBe(expected);
    }

    [Fact]
    public void GivenText_WhenCheckingCaseInsensitiveParts_ThenShouldReturnExpectedResults()
    {
        // Given
        const string value = "Carcass Framework";

        // When & Then
        value.ContainsIgnoreCase("FRAMEWORK").ShouldBeTrue();
        value.StartsWithIgnoreCase("carcass").ShouldBeTrue();
        value.EndsWithIgnoreCase("WORK").ShouldBeTrue();
        value.ContainsIgnoreCase(null).ShouldBeFalse();
        ((string?) null).StartsWithIgnoreCase("carcass").ShouldBeFalse();
        value.EndsWithIgnoreCase("missing").ShouldBeFalse();
    }

    [Fact]
    public void GivenString_WhenTruncated_ThenShouldApplyMaximumLengthAndSuffix()
    {
        // When & Then
        "abcdefgh".Truncate(6).ShouldBe("abc...");
        "abcdefgh".Truncate(2).ShouldBe("ab");
        "abc".Truncate(6).ShouldBe("abc");
        ((string?) null).Truncate(6).ShouldBeNull();
    }

    [Fact]
    public void GivenInvalidTruncateArguments_WhenTruncated_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => "abc".Truncate(-1));
        Should.Throw<ArgumentNullException>(() => "abc".Truncate(2, null!));
    }

    [Fact]
    public void GivenStringWithWhitespace_WhenRemoveWhitespace_ThenShouldReturnCompactString()
    {
        // When & Then
        " a b\tc\r\nd ".RemoveWhitespace().ShouldBe("abcd");
        ((string?) null).RemoveWhitespace().ShouldBeNull();
    }

    [Fact]
    public void GivenWords_WhenConvertingCase_ThenShouldUseWordBoundaries()
    {
        // When & Then
        "HTTPServer".ToKebabCase().ShouldBe("http-server");
        "hello_world Again".ToKebabCase().ShouldBe("hello-world-again");
        "---".ToKebabCase().ShouldBe(string.Empty);
        ((string?) null).ToKebabCase().ShouldBeNull();

        "hello_world again".ToPascalCase().ShouldBe("HelloWorldAgain");
        "HTTPServer".ToPascalCase().ShouldBe("HttpServer");
        "   ".ToPascalCase().ShouldBe("   ");

        "hello_world again".ToCamelCase().ShouldBe("helloWorldAgain");
        "HTTPServer".ToCamelCase().ShouldBe("httpServer");
        ((string?) null).ToCamelCase().ShouldBeNull();
    }

    [Fact]
    public void GivenSensitiveString_WhenMasked_ThenShouldKeepOnlyRequestedCharacters()
    {
        // When & Then
        "1234567890".Mask(2, 2).ShouldBe("12******90");
        "1234567890".Mask(visibleSuffix: 4).ShouldBe("******7890");
        "1234567890".Mask(visiblePrefix: 2).ShouldBe("12********");
        "1234567890".Mask(8, 4).ShouldBe("**********");
        string.Empty.Mask(2, 2).ShouldBe(string.Empty);
        ((string?) null).Mask(2, 2).ShouldBeNull();
    }

    [Fact]
    public void GivenNegativeMaskVisibility_WhenMasked_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => "value".Mask(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => "value".Mask(visibleSuffix: -1));
    }
}