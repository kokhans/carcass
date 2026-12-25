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

public sealed class ObjectAndExceptionExtensionsTests
{
    [Fact]
    public void GivenValues_WhenCheckingDefault_ThenShouldCompareAgainstTypeDefault()
    {
        // When & Then
        0.IsDefault().ShouldBeTrue();
        1.IsDefault().ShouldBeFalse();
        ((string?) null).IsDefault().ShouldBeTrue();
        string.Empty.IsDefault().ShouldBeFalse();
    }

    [Fact]
    public void GivenExceptionChain_WhenGettingBaseMessage_ThenShouldReturnInnermostMessage()
    {
        // Given
        Exception exception = new InvalidOperationException(
            "outer",
            new ArgumentException("middle", new InvalidOperationException("inner"))
        );

        // When & Then
        exception.GetBaseMessage().ShouldBe("inner");
    }

    [Fact]
    public void GivenExceptions_WhenCheckingCancellation_ThenShouldInspectBaseException()
    {
        // When & Then
        new OperationCanceledException().IsCancellation().ShouldBeTrue();
        new InvalidOperationException("outer", new OperationCanceledException()).IsCancellation().ShouldBeTrue();
        new InvalidOperationException("failure").IsCancellation().ShouldBeFalse();
    }

    [Fact]
    public void GivenNullException_WhenInspecting_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => ((Exception) null!).GetBaseMessage());
        Should.Throw<ArgumentNullException>(() => ((Exception) null!).IsCancellation());
    }
}