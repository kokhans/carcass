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

namespace Carcass.SignalR.Metrics;

/// <summary>
///     Records SignalR observability counters.
/// </summary>
public interface IHubMetrics
{
    /// <summary>
    ///     Records a successful publication.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    /// <param name="count">The number of messages published.</param>
    void RecordPublished(string hubName, int count = 1);

    /// <summary>
    ///     Records a failed publication.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    void RecordPublishFailed(string hubName);

    /// <summary>
    ///     Records a message queued to the outbox.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    void RecordOutboxQueued(string hubName);

    /// <summary>
    ///     Records a hub invocation.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    /// <param name="methodName">The method name.</param>
    void RecordInvocation(string hubName, string methodName);

    /// <summary>
    ///     Records a mapped hub error.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    /// <param name="errorType">The error type.</param>
    void RecordError(string hubName, string errorType);

    /// <summary>
    ///     Records an outbox dispatch retry.
    /// </summary>
    /// <param name="hubName">The hub name.</param>
    void RecordRetry(string hubName);
}