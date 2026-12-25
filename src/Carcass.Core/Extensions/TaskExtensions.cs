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

// ReSharper disable UnusedMember.Global

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for tasks and task sequences.
/// </summary>
public static class TaskExtensions
{
    /// <summary>
    ///     Executes an action after the task completes and preserves the task result.
    /// </summary>
    /// <typeparam name="T">The task result type.</typeparam>
    /// <param name="task">The task to inspect.</param>
    /// <param name="action">The action to execute with the result.</param>
    /// <returns>The original task result.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="task" /> or <paramref name="action" /> is null.
    /// </exception>
    public static async Task<T> TapAsync<T>(this Task<T> task, Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(action);

        T result = await task.ConfigureAwait(false);
        action(result);
        return result;
    }

    /// <summary>
    ///     Executes an action after the task completes.
    /// </summary>
    /// <param name="task">The task to inspect.</param>
    /// <param name="action">The action to execute.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="task" /> or <paramref name="action" /> is null.
    /// </exception>
    public static async Task TapAsync(this Task task, Action action)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(action);

        await task.ConfigureAwait(false);
        action();
    }

    /// <summary>
    ///     Maps the task result using the specified function.
    /// </summary>
    /// <typeparam name="T">The source result type.</typeparam>
    /// <typeparam name="TResult">The mapped result type.</typeparam>
    /// <param name="task">The task to map.</param>
    /// <param name="mapper">The mapping function.</param>
    /// <returns>A task representing the mapped result.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="task" /> or <paramref name="mapper" /> is null.
    /// </exception>
    public static async Task<TResult> MapAsync<T, TResult>(this Task<T> task, Func<T, TResult> mapper)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(mapper);

        T result = await task.ConfigureAwait(false);
        return mapper(result);
    }

    /// <summary>
    ///     Chains an asynchronous mapping operation to the task result.
    /// </summary>
    /// <typeparam name="T">The source result type.</typeparam>
    /// <typeparam name="TResult">The mapped result type.</typeparam>
    /// <param name="task">The task to bind.</param>
    /// <param name="binder">The asynchronous mapping function.</param>
    /// <returns>A task representing the bound result.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="task" /> or <paramref name="binder" /> is null.
    /// </exception>
    public static async Task<TResult> BindAsync<T, TResult>(
        this Task<T> task,
        Func<T, Task<TResult>> binder
    )
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(binder);

        T result = await task.ConfigureAwait(false);
        return await binder(result).ConfigureAwait(false);
    }

    /// <summary>
    ///     Waits for the task and ignores operation cancellation.
    /// </summary>
    /// <param name="task">The task to await.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="task" /> is null.</exception>
    public static async Task IgnoreCancellation(this Task task)
    {
        ArgumentNullException.ThrowIfNull(task);

        try
        {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Cancellation is intentionally ignored.
        }
    }

    /// <summary>
    ///     Waits for all tasks in the sequence to complete.
    /// </summary>
    /// <param name="tasks">The tasks to wait for.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tasks" /> is null.</exception>
    public static Task WhenAll(this IEnumerable<Task> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        return Task.WhenAll(tasks);
    }

    /// <summary>
    ///     Waits for all generic tasks in the sequence to complete.
    /// </summary>
    /// <typeparam name="T">The task result type.</typeparam>
    /// <param name="tasks">The tasks to wait for.</param>
    /// <returns>A task containing all results.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="tasks" /> is null.</exception>
    public static Task<T[]> WhenAll<T>(this IEnumerable<Task<T>> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        return Task.WhenAll(tasks);
    }
}