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

public sealed class ResultTests
{
    [Fact]
    public void GivenNoFailureDetails_WhenFail_ThenShouldThrowArgumentException()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(() => Result<Nothing>.Fail());
    }

    [Fact]
    public void GivenWhitespaceFailureReason_WhenFail_ThenShouldThrowArgumentException()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(() => Result<Nothing>.Fail(failureReason: "   "));
    }

    [Fact]
    public void GivenEmptyFailureReason_WhenFail_ThenShouldRemainFailed()
    {
        // Act
        Result<string> result = Result<string>.Fail(failureException: new InvalidOperationException());

        // Assert
        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void GivenExceptionWithoutMessage_WhenFail_ThenShouldRemainFailedWithTypeNameReason()
    {
        // Arrange
        Exception exception = new InvalidOperationException(string.Empty);

        // Act
        Result<string> result = Result<string>.Fail(exception);

        // Assert
        result.IsSuccess.ShouldBeFalse();
        result.FailureReason.ShouldBe(nameof(InvalidOperationException));
        result.FailureException.ShouldBeSameAs(exception);
    }

    [Fact]
    public void GivenPayload_WhenSuccess_ThenShouldBeSuccessful()
    {
        // Act
        Result<string> result = Result<string>.Success("payload");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Payload.ShouldBe("payload");
        result.FailureReason.ShouldBeNull();
        result.FailureException.ShouldBeNull();
    }

    [Fact]
    public void GivenFailedResult_WhenSerializedAndDeserialized_ThenShouldPreserveState()
    {
        // Arrange
        Result<Nothing> result = Result<Nothing>.Fail(new InvalidOperationException("Some error."));
        string resultJson = JsonSerializer.Serialize(result);

        // Act
        Result<Nothing>? deserialized = JsonSerializer.Deserialize<Result<Nothing>>(resultJson);

        // Assert
        deserialized.ShouldNotBeNull();
        deserialized.IsSuccess.ShouldBeFalse();
        deserialized.FailureReason.ShouldBe("Some error.");
    }

    [Fact]
    public void GivenSuccessfulResult_WhenSerializedAndDeserialized_ThenShouldPreserveState()
    {
        // Arrange
        Result<string> result = Result<string>.Success("value");
        string resultJson = JsonSerializer.Serialize(result);

        // Act
        Result<string>? deserialized = JsonSerializer.Deserialize<Result<string>>(resultJson);

        // Assert
        deserialized.ShouldNotBeNull();
        deserialized.IsSuccess.ShouldBeTrue();
        deserialized.Payload.ShouldBe("value");
    }
}