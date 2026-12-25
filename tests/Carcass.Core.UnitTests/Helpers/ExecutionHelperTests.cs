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

using Carcass.Core.Helpers;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Helpers;

public sealed class ExecutionHelperTests
{
    [Fact]
    public void GivenNullTask_WhenFireAndForget_ThenShouldThrowArgumentNullException()
    {
        // Arrange
        Task? task = null;

        // Act & Assert
        ArgumentNullException actual = Should.Throw<ArgumentNullException>(() => task!.FireAndForget());

        actual.ParamName.ShouldBe("task");
    }

    [Fact]
    public async Task GivenSuccessfulTask_WhenFireAndForget_ThenShouldNotInvokeErrorAction()
    {
        // Arrange
        TaskCompletionSource<bool> completed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        bool wasCalled = false;

        // Act
        Task task = Task.Run(async () =>
        {
            await Task.Delay(10);
            completed.SetResult(true);
        });

        task.FireAndForget(_ => wasCalled = true);

        // Assert
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(10);
        wasCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task GivenFaultedTask_WhenFireAndForget_ThenShouldRouteExceptionToErrorAction()
    {
        // Arrange
        InvalidOperationException expected = new("Boom");
        TaskCompletionSource<Exception> reported = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        Task.FromException(expected).FireAndForget(exception => reported.TrySetResult(exception));

        // Assert
        Exception actual = await reported.Task.WaitAsync(TimeSpan.FromSeconds(5));
        actual.ShouldBeSameAs(expected);
    }

    [Fact]
    public async Task GivenFaultedTaskAndNoErrorAction_WhenFireAndForget_ThenShouldObserveTaskException()
    {
        // Arrange
        Task faulted = Task.FromException(new InvalidOperationException("Observed"));

        // Act
        faulted.FireAndForget();

        // Assert
        await Task.Delay(10);
        faulted.IsFaulted.ShouldBeTrue();
        faulted.Exception.ShouldNotBeNull();
    }

    [Fact]
    public async Task GivenCanceledToken_WhenFireAndForget_ThenShouldNotThrowAndShouldRouteCancellation()
    {
        // Arrange
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();
        CancellationToken cancellationToken = cts.Token;
        TaskCompletionSource<Exception> reported = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        Exception? thrown = Record.Exception(() =>
            Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).FireAndForget(
                exception => reported.TrySetResult(exception),
                cancellationToken
            )
        );

        // Assert
        thrown.ShouldBeNull();
        Exception actual = await reported.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
        actual.ShouldBeOfType<OperationCanceledException>();
    }

    [Fact]
    public async Task GivenTaskFaultingAfterCancellation_WhenFireAndForget_ThenShouldStillObserveException()
    {
        // Arrange
        using CancellationTokenSource cts = new();
        TaskCompletionSource<bool> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        InvalidOperationException expected = new("Late failure");
        TaskCompletionSource<Exception> lateReported = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Task task = Task.Run(
            async () =>
            {
                started.SetResult(true);
                await release.Task;
                throw expected;
            },
            CancellationToken.None
        );

        // Act
        task.FireAndForget(
            exception =>
            {
                if (exception is InvalidOperationException)
                    lateReported.TrySetResult(exception);
            },
            cts.Token
        );
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
        await cts.CancelAsync();
        release.SetResult(true);

        // Assert
        Exception actual = await lateReported.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
        actual.ShouldBeSameAs(expected);
    }

    [Fact]
    public async Task GivenThrowingErrorAction_WhenFireAndForget_ThenShouldObserveHandlerException()
    {
        // Arrange
        TaskCompletionSource<bool> called = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        Task.FromException(new InvalidOperationException("Original")).FireAndForget(_ =>
        {
            called.TrySetResult(true);
            throw new InvalidOperationException("Handler failure");
        });

        // Assert
        bool wasCalled = await called.Task.WaitAsync(TimeSpan.FromSeconds(5));
        wasCalled.ShouldBeTrue();
    }
}