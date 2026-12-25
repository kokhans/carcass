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

public sealed class StringExtensionsExpandedTests
{
    [Fact]
    public void GivenStrings_WhenInspectingNullAndEmptyState_ThenShouldReturnExpectedResults()
    {
        // Given
        string? nullValue = null;
        const string emptyValue = "";
        const string whitespaceValue = "  ";
        const string value = "value";

        // When & Then
        nullValue.IsNullOrEmpty().ShouldBeTrue();
        emptyValue.IsNullOrEmpty().ShouldBeTrue();
        whitespaceValue.IsNullOrEmpty().ShouldBeFalse();
        value.IsNotNullOrEmpty().ShouldBeTrue();
        whitespaceValue.IsNullOrWhiteSpace().ShouldBeTrue();
        value.IsNotNullOrWhiteSpace().ShouldBeTrue();
        emptyValue.NullIfEmpty().ShouldBeNull();
        whitespaceValue.NullIfWhiteSpace().ShouldBeNull();
        value.NullIfEmpty().ShouldBe(value);
        emptyValue.DefaultIfNullOrEmpty("fallback").ShouldBe("fallback");
        whitespaceValue.DefaultIfNullOrWhiteSpace("fallback").ShouldBe("fallback");
        whitespaceValue.Or("fallback").ShouldBe("fallback");
        value.Or("fallback").ShouldBe(value);
    }

    [Fact]
    public void GivenStrings_WhenComparingAndSearching_ThenShouldReturnExpectedResults()
    {
        // Given
        const string value = "Hello world";
        string[] equalCandidates = ["other", "Hello world"];

        // When & Then
        value.EqualsAny(equalCandidates).ShouldBeTrue();
        value.EqualsAny("nope").ShouldBeFalse();
        value.ContainsAny("world", "missing").ShouldBeTrue();
        value.ContainsAll("Hello", "world").ShouldBeTrue();
        value.ContainsAll("Hello", "missing").ShouldBeFalse();
        value.ReplaceIgnoreCase("hello", "hi").ShouldBe("hi world");
        value.RemovePrefix("hello", StringComparison.OrdinalIgnoreCase).ShouldBe(" world");
        value.RemoveSuffix("WORLD", StringComparison.OrdinalIgnoreCase).ShouldBe("Hello ");
        value.RemovePrefix("missing").ShouldBe(value);
        value.RemoveSuffix("missing").ShouldBe(value);
    }

    [Fact]
    public void GivenDelimitedStrings_WhenExtractingParts_ThenShouldReturnExpectedSubstrings()
    {
        // When & Then
        "a-b-c".LeftOf("-").ShouldBe("a");
        "a-b-c".RightOf("-").ShouldBe("b-c");
        "[value]".Between("[", "]").ShouldBe("value");
        "[value".Between("[", "]").ShouldBeNull();
        "abcdef".Left(3).ShouldBe("abc");
        "abcdef".Right(2).ShouldBe("ef");
        "abcdef".Left(20).ShouldBe("abcdef");
        "abcdef".Right(0).ShouldBe(string.Empty);
        "abcdef".Mid(2, 3).ShouldBe("cde");
        "abcdef".Mid(20, 2).ShouldBe(string.Empty);
        ((string?) null).Left(2).ShouldBeNull();
    }

    [Fact]
    public void GivenInvalidIndexes_WhenSlicing_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => "value".Left(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => "value".Right(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => "value".Mid(-1, 1));
        Should.Throw<ArgumentOutOfRangeException>(() => "value".Mid(0, -1));
    }

    [Fact]
    public void GivenLongText_WhenInnerTruncating_ThenShouldKeepBothEnds()
    {
        // When & Then
        "0123456789".InnerTruncate(7).ShouldBe("01...89");
        "short".InnerTruncate(10).ShouldBe("short");
        "0123456789".InnerTruncate(2).ShouldBe("01");
        ((string?) null).InnerTruncate(5).ShouldBeNull();
    }

    [Fact]
    public void GivenText_WhenTransforming_ThenShouldReturnExpectedFormatting()
    {
        // When & Then
        "Hello world".WordCount().ShouldBe(2);
        "   ".WordCount().ShouldBe(0);
        "abc".Reverse().ShouldBe("cba");
        "one two three".ReverseWords().ShouldBe("three two one");
        "ab".Repeat(3).ShouldBe("ababab");
        "ab".Repeat(0).ShouldBe(string.Empty);
        "A man a plan a canal Panama".IsPalindrome().ShouldBeTrue();
        "abc".IsPalindrome().ShouldBeFalse();
        "hello WORLD".ToTitleCase().ShouldBe("Hello World");
        "HTTPServer".ToDisplayName().ShouldBe("HTTP Server");
        "value/".TrimTrailingSlash().ShouldBe("value");
    }

    [Fact]
    public void GivenInvalidRepeatArguments_WhenRepeating_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => "value".Repeat(-1));
        Should.Throw<ArgumentNullException>(() => "value".DefaultIfNullOrEmpty(null!));
    }

    [Fact]
    public void GivenStrings_WhenValidatingFormats_ThenShouldReturnExpectedResults()
    {
        // When & Then
        "123.45".IsNumeric().ShouldBeTrue();
        "abc".IsNumeric().ShouldBeFalse();
        "123".IsInteger().ShouldBeTrue();
        "123.45".IsInteger().ShouldBeFalse();
        "true".IsBoolean().ShouldBeTrue();
        "yes".IsBoolean().ShouldBeFalse();
        Guid.NewGuid().ToString().IsGuid().ShouldBeTrue();
        "not-guid".IsGuid().ShouldBeFalse();
        "2026-12-25".IsDateTime().ShouldBeTrue();
        "not-date".IsDateTime().ShouldBeFalse();
        "https://example.com/path".IsValidUri().ShouldBeTrue();
        "/relative/path".IsValidUri().ShouldBeFalse();
    }

    [Fact]
    public void GivenStrings_WhenConvertingValues_ThenShouldReturnParsedOrFallbackValues()
    {
        // When & Then
        "42".ToInt32().ShouldBe(42);
        "bad".ToInt32(7).ShouldBe(7);
        "9223372036854775807".ToInt64().ShouldBe(long.MaxValue);
        "12.5".ToDecimal().ShouldBe(12.5m);
        "2.5".ToDouble().ShouldBe(2.5d);
        "true".ToBoolean().ShouldBeTrue();
        "bad".ToBoolean(true).ShouldBeTrue();
        "2026-12-25".ToDateTime().Date.ShouldBe(new DateTime(2026, 12, 25));
        Guid guid = Guid.NewGuid();
        guid.ToString().ToGuid().ShouldBe(guid);
        "invalid".ToGuid().ShouldBe(Guid.Empty);
    }

    [Fact]
    public void GivenText_WhenEncodingBytesAndBase64_ThenShouldRoundTrip()
    {
        // Given
        const string value = "Carcass";

        // When
        byte[] bytes = value.ToUtf8Bytes()!;
        string encoded = value.ToBase64()!;
        bool decoded = encoded.TryFromBase64(out string? roundTrip);
        MemoryStream stream = value.ToMemoryStream()!;

        // Then
        bytes.ShouldNotBeEmpty();
        encoded.FromBase64().ShouldBe(value);
        decoded.ShouldBeTrue();
        roundTrip.ShouldBe(value);
        stream.ReadToEnd().ShouldBe(value);
        Should.Throw<FormatException>(() => "not-base64".FromBase64());
        "not-base64".TryFromBase64(out _).ShouldBeFalse();
    }

    [Fact]
    public void GivenText_WhenComputingHash_ThenShouldReturnKnownSha256()
    {
        // When & Then
        "abc".ComputeSha256().ShouldBe("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
        ((string?) null).ComputeSha256().ShouldBeNull();
    }

    [Fact]
    public void GivenMarkupAndLines_WhenProcessing_ThenShouldReturnCleanValues()
    {
        // When & Then
        "<p>Hello <b>World</b></p>".StripHtmlTags().ShouldBe("Hello World");
        "a\r\nb\nc\rd".SplitLines().ToArray().ShouldBe(["a", "b", "c", "d"]);
        "abcdefg".SplitIntoChunks(3).ToArray().ShouldBe(["abc", "def", "g"]);
        "a\r\nb\rc".NormalizeLineEndings("\n").ShouldBe("a\nb\nc");
        string.Empty.SplitLines().ShouldBeEmpty();
    }
}