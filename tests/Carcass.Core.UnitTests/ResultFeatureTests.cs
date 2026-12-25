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

using System.Globalization;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests;

public sealed class ResultFeatureTests
{
    [Fact]
    public void GivenSuccessfulResult_WhenMap_ThenShouldTransformPayload()
    {
        // Arrange
        Result<int> result = Result<int>.Success(21);

        // Act
        Result<string> mapped = result.Map(value => (value * 2).ToString(CultureInfo.InvariantCulture));

        // Assert
        mapped.IsSuccess.ShouldBeTrue();
        mapped.Payload.ShouldBe("42");
    }

    [Fact]
    public void GivenFailedResult_WhenMap_ThenShouldPreserveFailureDetails()
    {
        // Arrange
        Dictionary<string, string> data = new() { { "key", "value" } };
        Result<int> result = Result<int>.Fail(
            new InvalidOperationException("Failure"),
            failureType: typeof(Dictionary<string, string>),
            failureData: data
        );

        // Act
        Result<string> mapped = result.Map(value => value.ToString(CultureInfo.InvariantCulture));

        // Assert
        mapped.IsSuccess.ShouldBeFalse();
        mapped.FailureReason.ShouldBe("Failure");
        mapped.FailureException.ShouldBeSameAs(result.FailureException);
        mapped.FailureData.ShouldNotBeNull();
        mapped.FailureData.Value.Key.ShouldBe(typeof(Dictionary<string, string>));
        mapped.FailureData.Value.Value.ShouldBeSameAs(data);
    }

    [Fact]
    public void GivenSuccessfulResult_WhenMapThrows_ThenShouldReturnFailure()
    {
        // Arrange
        Result<int> result = Result<int>.Success(1);

        // Act
        Result<string> mapped = result.Map<string>(_ => throw new InvalidOperationException("Mapper failed."));

        // Assert
        mapped.IsSuccess.ShouldBeFalse();
        mapped.FailureException.ShouldBeOfType<InvalidOperationException>();
        mapped.FailureReason.ShouldBe("Mapper failed.");
    }

    [Fact]
    public void GivenSuccessfulResult_WhenBind_ThenShouldReturnBoundResult()
    {
        // Arrange
        Result<int> result = Result<int>.Success(2);

        // Act
        Result<string> bound = result.Bind(value =>
            Result<string>.Success(value.ToString(CultureInfo.InvariantCulture)));

        // Assert
        bound.IsSuccess.ShouldBeTrue();
        bound.Payload.ShouldBe("2");
    }

    [Fact]
    public void GivenSuccessfulResult_WhenBindReturnsNull_ThenShouldReturnFailure()
    {
        // Arrange
        Result<int> result = Result<int>.Success(2);

        // Act
        Result<string> bound = result.Bind<string>(_ => null!);

        // Assert
        bound.IsSuccess.ShouldBeFalse();
        bound.FailureException.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void GivenSuccessAndFailureResults_WhenMatch_ThenShouldInvokeCorrectSelector()
    {
        // Arrange
        Result<int> success = Result<int>.Success(10);
        Result<int> failure = Result<int>.Fail(failureReason: "Failed");

        // Act & Assert
        success.Match(
            value => value * 2,
            _ => -1
        ).ShouldBe(20);
        failure.Match(
            value => value * 2,
            _ => -1
        ).ShouldBe(-1);
    }

    [Fact]
    public void GivenNonGenericResult_WhenSuccessOrFail_ThenShouldExposeState()
    {
        // Act
        Result success = Result.Success();
        Result failure = Result.Fail(failureReason: "Failed");

        // Assert
        success.IsSuccess.ShouldBeTrue();
        success.FailureReason.ShouldBeNull();
        failure.IsSuccess.ShouldBeFalse();
        failure.FailureReason.ShouldBe("Failed");
    }

    [Fact]
    public void GivenFailureData_WhenSerializedAndDeserialized_ThenShouldRoundTrip()
    {
        // Arrange
        Dictionary<string, string> data = new() { { "key", "value" } };
        Result<int> result = Result<int>.Fail(
            new InvalidOperationException("Failed"),
            failureType: typeof(Dictionary<string, string>),
            failureData: data
        );

        // Act
        string json = JsonSerializer.Serialize(result);
        Result<int>? deserialized = JsonSerializer.Deserialize<Result<int>>(json);

        // Assert
        deserialized.ShouldNotBeNull();
        deserialized.IsSuccess.ShouldBeFalse();
        deserialized.FailureReason.ShouldBe("Failed");
        deserialized.FailureData.ShouldNotBeNull();
        deserialized.FailureData.Value.Key.ShouldBe(typeof(Dictionary<string, string>));
        deserialized.FailureData.Value.Value
            .ShouldBeOfType<Dictionary<string, string>>()["key"]
            .ShouldBe("value");
    }

    [Fact]
    public async Task GivenCanceledToken_WhenExecuteAsync_ThenShouldPropagateCancellation()
    {
        // Arrange
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(() =>
            ResultExecutor.ExecuteAsync(_ => Task.FromResult(1), cts.Token)
        );
    }

    [Fact]
    public async Task GivenCanceledFunc_WhenExecuteAsync_ThenShouldPropagateCancellation()
    {
        // Arrange
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(() =>
            ResultExecutor.ExecuteAsync<string>(token =>
            {
                token.ThrowIfCancellationRequested();
                return Task.FromResult("never");
            }, cts.Token)
        );
    }
}