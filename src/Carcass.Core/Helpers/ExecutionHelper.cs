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

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Helpers;

/// <summary>
///     Provides utility methods for task execution scenarios.
/// </summary>
public static class ExecutionHelper
{
    /// <summary>
    ///     Executes the given task without awaiting it and routes any exception to the provided error action.
    /// </summary>
    /// <remarks>
    ///     The returned task is always observed: exceptions never escape unobserved. If
    ///     <paramref name="cancellationToken" /> is canceled, an <see cref="OperationCanceledException" /> is routed to
    ///     <paramref name="errorAction" />; the underlying task keeps running and any subsequent failure is also observed
    ///     and routed. Exceptions thrown by <paramref name="errorAction" /> are observed and ignored.
    /// </remarks>
    /// <param name="task">The task to execute.</param>
    /// <param name="errorAction">
    ///     The action to invoke if an exception occurs during the execution of the task. This parameter
    ///     is optional.
    /// </param>
    /// <param name="cancellationToken">
    ///     The token to monitor for cancellation requests. This parameter is optional.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="task" /> is null.</exception>
    public static void FireAndForget(
        this Task task,
        Action<Exception>? errorAction = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentVerifier.NotNull(task, nameof(task));

        _ = ExecuteAsync(task, errorAction, cancellationToken);
    }

    private static async Task ExecuteAsync(
        Task task,
        Action<Exception>? errorAction,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (!task.IsCompleted)
                _ = task.ContinueWith(
                    completedTask => Observe(completedTask.Exception?.GetBaseException(), errorAction),
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default
                );
            else if (task.IsFaulted)
                Observe(task.Exception?.GetBaseException(), errorAction);

            Observe(new OperationCanceledException(cancellationToken), errorAction);
        }
        catch (Exception exception)
        {
            Observe(exception, errorAction);
        }
    }

    private static void Observe(Exception? exception, Action<Exception>? errorAction)
    {
        if (exception is null || errorAction is null)
            return;

        try
        {
            errorAction(exception);
        }
        catch
        {
            // Intentionally ignored: fire-and-forget must not surface error-handler failures.
        }
    }
}