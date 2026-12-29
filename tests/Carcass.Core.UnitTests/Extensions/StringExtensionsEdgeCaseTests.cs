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

public sealed class StringExtensionsEdgeCaseTests
{
    [Fact]
    public void GivenLongInput_WhenToSlugWithMaxLength_ThenShouldNotExceedLimitAndTrimTrailingDash()
    {
        // Act
        string? actual = "Hello World".ToSlug(6);

        // Assert
        actual.ShouldBe("hello");
        actual!.Length.ShouldBeLessThanOrEqualTo(6);
    }

    [Fact]
    public void GivenAcronym_WhenToSnakeCase_ThenShouldUseInvariantCulture()
    {
        // Act
        string? actual = "HTMLParser".ToSnakeCase();

        // Assert
        actual.ShouldBe("html_parser");
    }

    [Fact]
    public void GivenInvalidMaxLength_WhenToSlug_ThenShouldThrowArgumentOutOfRangeException()
    {
        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => "value".ToSlug(0));
    }

    [Fact]
    public void GivenNullOrWhitespace_WhenToSnakeCaseAndToSlug_ThenShouldReturnInput()
    {
        // Act & Assert
        ((string?) null).ToSnakeCase().ShouldBeNull();
        "   ".ToSnakeCase().ShouldBe("   ");
        ((string?) null).ToSlug().ShouldBeNull();
        "   ".ToSlug().ShouldBeNull();
        "foo bar-baz".ToSnakeCase().ShouldBe("foo_bar_baz");
    }
}