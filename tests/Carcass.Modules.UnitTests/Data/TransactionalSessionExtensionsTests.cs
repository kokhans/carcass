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

using Carcass.Data.Core.Sessions.Abstracts;
using Carcass.Data.Core.Sessions.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Data;

public sealed class TransactionalSessionExtensionsTests
{
    [Fact]
    public async Task GivenTransactionalSession_WhenExecutingOperation_ThenShouldCommitAndReturnResult()
    {
        // Arrange
        TestSession session = new();

        // Act
        int result = await session.ExecuteInTransactionAsync(_ =>
            {
                session.Events.Add("operation");
                return Task.FromResult(42);
            }
        );

        // Assert
        result.ShouldBe(42);
        session.Events.ShouldBe(["begin", "operation", "commit"]);
        session.HasActiveTransaction.ShouldBeFalse();
        session.TransactionId.ShouldBeNull();
    }

    [Fact]
    public async Task GivenTransactionalSession_WhenOperationThrows_ThenShouldRollbackAndPreserveFailure()
    {
        // Arrange
        TestSession session = new();

        // Act
        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            session.ExecuteInTransactionAsync(_ => Task.FromException(new InvalidOperationException("failure")))
        );

        // Assert
        exception.Message.ShouldBe("failure");
        session.Events.ShouldBe(["begin", "rollback"]);
        session.HasActiveTransaction.ShouldBeFalse();
    }

    [Fact]
    public async Task GivenActiveTransaction_WhenExecutingOperation_ThenShouldThrowWithoutStartingAnotherTransaction()
    {
        // Arrange
        TestSession session = new();
        await session.BeginTransactionAsync();

        // Act & Assert
        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            session.ExecuteInTransactionAsync(_ => Task.CompletedTask)
        );

        exception.Message.ShouldBe("A transaction is already active.");
        session.Events.ShouldBe(["begin"]);
        session.HasActiveTransaction.ShouldBeTrue();
    }

    [Fact]
    public async Task GivenTransactionalSession_WhenRollbackFails_ThenShouldPreserveOperationFailure()
    {
        // Arrange
        TestSession session = new() {RollbackException = new InvalidOperationException("rollback failure")};

        // Act
        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            session.ExecuteInTransactionAsync(_ =>
                Task.FromException(new InvalidOperationException("operation failure")))
        );

        // Assert
        exception.Message.ShouldBe("operation failure");
        session.Events.ShouldBe(["begin", "rollback", "rollback-failed"]);
    }

    private sealed class TestSession : ITransactionalSession<string>
    {
        public string? TransactionId { get; private set; }

        public bool HasActiveTransaction => TransactionId is not null;

        public List<string> Events { get; } = [];

        public Exception? RollbackException { get; init; }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (HasActiveTransaction)
                throw new InvalidOperationException("A transaction is already active.");

            TransactionId = "transaction-1";
            Events.Add("begin");

            return Task.CompletedTask;
        }

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!HasActiveTransaction)
                throw new InvalidOperationException("The transaction has not been started.");

            TransactionId = null;
            Events.Add("commit");

            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!HasActiveTransaction)
                throw new InvalidOperationException("The transaction has not been started.");

            Events.Add("rollback");
            if (RollbackException is not null)
            {
                Events.Add("rollback-failed");
                return Task.FromException(RollbackException);
            }

            TransactionId = null;

            return Task.CompletedTask;
        }
    }
}