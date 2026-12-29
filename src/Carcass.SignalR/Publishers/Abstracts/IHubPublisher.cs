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

using Carcass.SignalR.Messages;
using Carcass.SignalR.Targeting;
using Microsoft.AspNetCore.SignalR;

namespace Carcass.SignalR.Publishers.Abstracts;

/// <summary>
///     Publishes typed message envelopes to a SignalR hub.
/// </summary>
/// <typeparam name="THub">The hub type.</typeparam>
public interface IHubPublisher<THub> where THub : Hub
{
    /// <summary>
    ///     Publishes a message envelope to the target.
    /// </summary>
    /// <typeparam name="TPayload">The payload type.</typeparam>
    /// <param name="envelope">The message envelope.</param>
    /// <param name="target">The optional target. Defaults to all tenant connections.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    Task PublishAsync<TPayload>(
        HubMessageEnvelope<TPayload> envelope,
        HubTarget? target = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Queues a message envelope in the outbox for reliable dispatch.
    /// </summary>
    /// <typeparam name="TPayload">The payload type.</typeparam>
    /// <param name="envelope">The message envelope.</param>
    /// <param name="target">The optional target. Defaults to all tenant connections.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    Task PublishViaOutboxAsync<TPayload>(
        HubMessageEnvelope<TPayload> envelope,
        HubTarget? target = null,
        CancellationToken cancellationToken = default
    );
}