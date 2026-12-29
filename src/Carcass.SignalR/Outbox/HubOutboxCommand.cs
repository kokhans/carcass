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
using Carcass.SignalR.Messages;
using Carcass.SignalR.Targeting;

namespace Carcass.SignalR.Outbox;

/// <summary>
///     Serialized SignalR publication command stored in the outbox.
/// </summary>
public sealed class HubOutboxCommand
{
    /// <summary>
    ///     Gets or sets the hub type assembly-qualified name.
    /// </summary>
    public string HubTypeName { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets the target kind.
    /// </summary>
    public HubTargetKind TargetKind { get; set; }

    /// <summary>
    ///     Gets or sets the optional group name.
    /// </summary>
    public string? GroupName { get; set; }

    /// <summary>
    ///     Gets or sets the optional user identifier.
    /// </summary>
    public string? UserId { get; set; }

    /// <summary>
    ///     Gets or sets the optional connection identifier.
    /// </summary>
    public string? ConnectionId { get; set; }

    /// <summary>
    ///     Gets or sets the optional connection identifiers.
    /// </summary>
    public List<string> ConnectionIds { get; set; } = [];

    /// <summary>
    ///     Gets or sets the JSON message envelope.
    /// </summary>
    public HubMessageEnvelope<JsonElement> Envelope { get; set; } = new()
    {
        Payload = JsonSerializer.SerializeToElement(new Dictionary<string, object?>())
    };

    /// <summary>
    ///     Converts the command to a hub target.
    /// </summary>
    /// <returns>The hub target.</returns>
    public HubTarget ToTarget() => TargetKind switch
    {
        HubTargetKind.All => HubTarget.All(),
        HubTargetKind.Group => HubTarget.Group(GroupName ?? string.Empty),
        HubTargetKind.User => HubTarget.User(UserId ?? string.Empty),
        HubTargetKind.Connection => HubTarget.Connection(ConnectionId ?? string.Empty),
        HubTargetKind.Connections => HubTarget.Connections(ConnectionIds),
        HubTargetKind.ExcludeConnection => HubTarget.ExcludeConnection(ConnectionId ?? string.Empty),
        _ => throw new InvalidOperationException($"Unsupported SignalR target kind '{TargetKind}'.")
    };
}