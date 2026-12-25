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

using System.Text;
using Carcass.Core.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Extensions;

public sealed class UtilityExtensionsExpandedTests
{
    [Fact]
    public void GivenCharacters_WhenInspectingClassification_ThenShouldReturnExpectedResults()
    {
        // When & Then
        'a'.IsAsciiLetter().ShouldBeTrue();
        'Z'.IsAsciiLetter().ShouldBeTrue();
        '1'.IsAsciiLetter().ShouldBeFalse();
        '1'.IsAsciiDigit().ShouldBeTrue();
        'a'.IsAsciiDigit().ShouldBeFalse();
        'a'.IsAsciiLetterOrDigit().ShouldBeTrue();
        '!'.IsAsciiLetterOrDigit().ShouldBeFalse();
        'f'.IsHexDigit().ShouldBeTrue();
        'G'.IsHexDigit().ShouldBeFalse();
        'a'.IsVowel().ShouldBeTrue();
        'E'.IsVowel().ShouldBeTrue();
        'b'.IsConsonant().ShouldBeTrue();
        'a'.IsConsonant().ShouldBeFalse();
        'x'.Repeat(3).ShouldBe("xxx");
        Should.Throw<ArgumentOutOfRangeException>(() => 'x'.Repeat(-1));
    }

    [Fact]
    public void GivenBooleans_WhenExecutingAndConverting_ThenShouldReturnExpectedResults()
    {
        // Given
        List<string> observed = [];

        // When & Then
        true.IfTrue(() => observed.Add("true"));
        false.IfFalse(() => observed.Add("false"));
        true.IfTrueElse(() => observed.Add("if-true"), () => observed.Add("if-false"));
        false.IfTrueElse(() => observed.Add("if-true"), () => observed.Add("if-false"));
        observed.ShouldBe(["true", "false", "if-true", "if-false"]);
        true.ToYesNo().ShouldBe("Yes");
        false.ToYesNo("Y", "N").ShouldBe("N");
        true.ToInt32().ShouldBe(1);
        false.ToInt32().ShouldBe(0);
        true.Toggle().ShouldBeFalse();
        Should.Throw<ArgumentNullException>(() => true.IfTrue(null!));
    }

    [Fact]
    public void GivenGuids_WhenInspectingAndConverting_ThenShouldReturnExpectedResults()
    {
        // Given
        Guid guid = Guid.NewGuid();

        // When
        string base64 = guid.ToBase64String();
        Guid? parsed = base64.FromBase64Guid();

        // Then
        Guid.Empty.IsEmpty().ShouldBeTrue();
        guid.IsNotEmpty().ShouldBeTrue();
        parsed.ShouldBe(guid);
        guid.ToStringWithoutHyphens().Length.ShouldBe(32);
        guid.ToStringWithoutHyphens().ShouldNotContain("-");
        "invalid".FromBase64Guid().ShouldBeNull();
        ((string?) null).FromBase64Guid().ShouldBeNull();
        
    }

    [Fact]
    public void GivenStringBuilder_WhenAppendingConditionally_ThenShouldUpdateContent()
    {
        // Given
        StringBuilder builder = new("start");

        // When
        builder
            .AppendIf(true, "-yes")
            .AppendIf(false, "-no")
            .AppendIfNotNull("-value")
            .AppendIfNotNull(null)
            .AppendLineIfNotNull(null)
            .AppendJoin(",", ["a", null, "b"]);

        // Then
        builder.ToString().ShouldBe("start-yes-valuea,,b");
    }

    [Fact]
    public void GivenStringBuilder_WhenAppendingLineConditionally_ThenShouldAddLineTerminator()
    {
        // Given
        StringBuilder builder = new();

        // When
        builder.AppendLineIf(true, "line").AppendLineIf(false, "skip");

        // Then
        builder.ToString().ShouldBe($"line{Environment.NewLine}");
    }

    [Fact]
    public void GivenStringBuilder_WhenTrimming_ThenShouldRemoveRequestedCharacters()
    {
        // Given
        StringBuilder builder = new("***value***");

        // When
        builder.TrimStart('*').TrimEnd('*');

        // Then
        builder.ToString().ShouldBe("value");
    }

    [Fact]
    public void GivenByteArrays_WhenConvertingAndCombining_ThenShouldReturnExpectedResults()
    {
        // Given
        byte[] first = [1, 2];
        byte[] second = [3, 4];

        // When
        byte[] combined = first.Combine(second);
        byte[] slice = combined.CopySlice(1, 2);
        MemoryStream stream = combined.ToMemoryStream()!;

        // Then
        first.ToHexString().ShouldBe("0102");
        first.ToBase64String().ShouldBe("AQI=");
        "AQI=".Base64ToBytes().ShouldBe(first);
        Encoding.UTF8.GetBytes("hi").ToUtf8String().ShouldBe("hi");
        combined.ShouldBe([1, 2, 3, 4]);
        slice.ShouldBe([2, 3]);
        stream.ToByteArray().ShouldBe(combined);
        Should.Throw<ArgumentOutOfRangeException>(() => first.CopySlice(1, 5));
        ((byte[]?) null).ToHexString().ShouldBeNull();
    }

    [Fact]
    public void GivenStream_WhenReadingWritingAndRewinding_ThenShouldPreserveContent()
    {
        // Given
        using MemoryStream stream = new();

        // When
        stream.WriteString("hello");
        stream.Rewind();
        string text = stream.ReadToEnd()!;
        stream.Rewind();
        using MemoryStream copy = stream.ToMemoryStream();

        // Then
        text.ShouldBe("hello");
        copy.ToByteArray().ShouldBe(Encoding.UTF8.GetBytes("hello"));
    }

    [Fact]
    public void GivenNonSeekableStream_WhenRewinding_ThenShouldThrow()
    {
        // Given
        using NonSeekableStream stream = new();

        // Act & Assert
        Should.Throw<NotSupportedException>(() => stream.Rewind());
    }

    [Fact]
    public void GivenUri_WhenInspectingAndUpdatingQuery_ThenShouldReturnExpectedValues()
    {
        // Given
        Uri uri = new("https://example.com/files/report.txt?x=1&name=hello+world");

        // When
        IReadOnlyDictionary<string, string> parameters = uri.GetQueryParameters();
        Uri added = uri.AddQueryParameter("y", "2");
        Uri updated = added.AddQueryParameter("x", "10");
        Uri removed = updated.RemoveQueryParameter("name");

        // Then
        uri.IsWebUri().ShouldBeTrue();
        new Uri("ftp://example.com/file").IsWebUri().ShouldBeFalse();
        uri.GetQueryString().ShouldBe("x=1&name=hello+world");
        parameters["x"].ShouldBe("1");
        parameters["name"].ShouldBe("hello world");
        added.GetQueryParameters()["y"].ShouldBe("2");
        updated.GetQueryParameters()["x"].ShouldBe("10");
        removed.GetQueryParameters().ContainsKey("name").ShouldBeFalse();
        uri.GetFileName().ShouldBe("report.txt");
    }

    [Fact]
    public async Task GivenTasks_WhenTappingMappingAndBinding_ThenShouldPreserveAndTransformResults()
    {
        // Given
        List<int> observed = [];

        // When
        int tapped = await Task.FromResult(5).TapAsync(observed.Add);
        int mapped = await Task.FromResult(5).MapAsync(value => value * 2);
        int bound = await Task.FromResult(5).BindAsync(value => Task.FromResult(value + 1));
        int[] all = await new[] {Task.FromResult(1), Task.FromResult(2)}.WhenAll();

        // Then
        tapped.ShouldBe(5);
        observed.ShouldBe([5]);
        mapped.ShouldBe(10);
        bound.ShouldBe(6);
        all.ShouldBe([1, 2]);

        await Should.NotThrowAsync(() => Task.FromCanceled(new CancellationToken(true)).IgnoreCancellation());
    }

    [Fact]
    public async Task GivenTasks_WhenExecutingSynchronousTap_ThenShouldInvokeAction()
    {
        // Given
        bool executed = false;

        // When
        await Task.CompletedTask.TapAsync(() => executed = true);

        // Then
        executed.ShouldBeTrue();
    }

    [Fact]
    public void GivenDelegates_WhenInvokingSafely_ThenShouldReturnExpectedResults()
    {
        // Given
        int value = 0;
        Action? missingAction = null;
        Action action = () => value++;
        Action<int> actionWithArgument = increment => value += increment;
        Func<int>? missingFunc = null;
        Func<int, int> func = increment => value + increment;

        // When & Then
        missingAction.InvokeIfNotNull();
        action.InvokeIfNotNull();
        actionWithArgument.InvokeIfNotNull(2);
        value.ShouldBe(3);
        missingFunc.InvokeOrDefault(10).ShouldBe(10);
        func.InvokeOrDefault(4, 0).ShouldBe(7);
    }

    [Fact]
    public void GivenEventHandlers_WhenRaising_ThenShouldInvokeOnlySubscribedHandlers()
    {
        // Given
        EventHandler? handler = null;
        int raised = 0;
        handler += (_, _) => raised++;

        EventHandler<EventArgs> genericHandler = null!;
        int genericRaised = 0;
        genericHandler += (_, _) => genericRaised++;

        // When
        handler.Raise(null, EventArgs.Empty);
        genericHandler.Raise(null, EventArgs.Empty);

        // Then
        raised.ShouldBe(1);
        genericRaised.ShouldBe(1);
    }

    private sealed class NonSeekableStream : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => 0;
        public override long Position
        {
            get => 0;
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) =>
            0;

        public override long Seek(long offset, SeekOrigin origin) =>
            throw new NotSupportedException();

        public override void SetLength(long value) =>
            throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();
    }
}