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
using Carcass.SignalR.Publishers.Abstracts;
using Carcass.SignalR.Targeting;
using Microsoft.AspNetCore.SignalR;

namespace Carcass.SignalR.Testing;

/// <summary>
///     Test publisher that records published SignalR messages without sending them.
/// </summary>
/// <typeparam name="THub">The hub type.</typeparam>
public sealed class RecordingHubPublisher<THub> : IHubPublisher<THub> where THub : Hub
{
    private readonly List<RecordedHubPublication> _publications = [];

    /// <summary>
    ///     Gets the recorded publications.
    /// </summary>
    public IReadOnlyList<RecordedHubPublication> Publications => _publications.AsReadOnly();

    /// <summary>
    ///     Publishes a message envelope and records it.
    /// </summary>
    /// <typeparam name="TPayload">The payload type.</typeparam>
    /// <param name="envelope">The message envelope.</param>
    /// <param name="target">The optional target.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A completed task.</returns>
    public Task PublishAsync<TPayload>(
        HubMessageEnvelope<TPayload> envelope,
        HubTarget? target = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        _publications.Add(new RecordedHubPublication(envelope, target ?? HubTarget.All(), false));
        return Task.CompletedTask;
    }

    /// <summary>
    ///     Records an outbox publication request.
    /// </summary>
    /// <typeparam name="TPayload">The payload type.</typeparam>
    /// <param name="envelope">The message envelope.</param>
    /// <param name="target">The optional target.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>A completed task.</returns>
    public Task PublishViaOutboxAsync<TPayload>(
        HubMessageEnvelope<TPayload> envelope,
        HubTarget? target = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        _publications.Add(new RecordedHubPublication(envelope, target ?? HubTarget.All(), true));
        return Task.CompletedTask;
    }

    /// <summary>
    ///     Clears recorded publications.
    /// </summary>
    public void Clear() => _publications.Clear();
}

/// <summary>
///     Represents a publication recorded by <see cref="RecordingHubPublisher{THub}" />.
/// </summary>
/// <param name="Envelope">The published envelope.</param>
/// <param name="Target">The publication target.</param>
/// <param name="ViaOutbox">Whether the publication was queued via the outbox.</param>
public sealed record RecordedHubPublication(object Envelope, HubTarget Target, bool ViaOutbox);