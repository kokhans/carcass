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

using Carcass.Core;
using Carcass.Data.Core.Sessions.Abstracts;

namespace Carcass.Data.Core.Sessions.Extensions;

/// <summary>
///     Provides transaction execution helpers for transactional sessions.
/// </summary>
public static class TransactionalSessionExtensions
{
    /// <summary>
    ///     Executes an operation inside a transaction and commits it when the operation succeeds.
    /// </summary>
    /// <typeparam name="TTransactionId">The type of the transaction identifier.</typeparam>
    /// <param name="session">The transactional session.</param>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown if <paramref name="session" /> or <paramref name="operation" /> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown if the session already has an active transaction.
    /// </exception>
    public static async Task ExecuteInTransactionAsync<TTransactionId>(
        this ITransactionalSession<TTransactionId> session,
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentVerifier.NotNull(session, nameof(session));
        ArgumentVerifier.NotNull(operation, nameof(operation));

        if (session.HasActiveTransaction)
            throw new InvalidOperationException("A transaction is already active.");

        await session.BeginTransactionAsync(cancellationToken);

        try
        {
            await operation(cancellationToken);
            await session.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await TryRollbackAsync(session);
            throw;
        }
    }

    /// <summary>
    ///     Executes an operation inside a transaction, commits it when the operation succeeds, and returns its result.
    /// </summary>
    /// <typeparam name="TTransactionId">The type of the transaction identifier.</typeparam>
    /// <typeparam name="TResult">The type of the operation result.</typeparam>
    /// <param name="session">The transactional session.</param>
    /// <param name="operation">The operation to execute.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation and returns the operation result.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown if <paramref name="session" /> or <paramref name="operation" /> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown if the session already has an active transaction.
    /// </exception>
    public static async Task<TResult> ExecuteInTransactionAsync<TTransactionId, TResult>(
        this ITransactionalSession<TTransactionId> session,
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentVerifier.NotNull(session, nameof(session));
        ArgumentVerifier.NotNull(operation, nameof(operation));

        if (session.HasActiveTransaction)
            throw new InvalidOperationException("A transaction is already active.");

        await session.BeginTransactionAsync(cancellationToken);

        try
        {
            TResult result = await operation(cancellationToken);
            await session.CommitTransactionAsync(cancellationToken);
            return result;
        }
        catch
        {
            await TryRollbackAsync(session);
            throw;
        }
    }

    private static async Task TryRollbackAsync<TTransactionId>(ITransactionalSession<TTransactionId> session)
    {
        try
        {
            if (session.HasActiveTransaction)
                await session.RollbackTransactionAsync(CancellationToken.None);
        }
        catch
        {
            // Preserve the original operation failure.
        }
    }
}