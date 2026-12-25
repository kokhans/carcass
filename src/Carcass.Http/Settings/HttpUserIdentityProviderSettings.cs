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

namespace Carcass.Http.Settings;

// ReSharper disable once ClassNeverInstantiated.Global
/// <summary>
///     Represents the settings configuration for the HTTP User Identity Provider.
///     This class holds information related to the user identity claim used
///     to identify users based on HTTP context.
/// </summary>
public sealed class HttpUserIdentityProviderSettings
{
    /// <summary>
    ///     Represents the settings required for the HTTP-based User Identity Provider.
    /// </summary>
    public HttpUserIdentityProviderSettings(string userIdClaim)
    {
        ArgumentVerifier.NotNull(userIdClaim, nameof(userIdClaim));

        UserIdClaim = userIdClaim;
    }

    /// <summary>
    ///     Represents the claim type that identifies the user ID in the authentication token or context.
    /// </summary>
    /// <value>
    ///     A string that specifies the claim type used to extract the user identifier.
    /// </value>
    /// <exception cref="ArgumentNullException">
    ///     Thrown during object instantiation when the provided claim type is null or invalid.
    /// </exception>
    public string UserIdClaim { get; }
}