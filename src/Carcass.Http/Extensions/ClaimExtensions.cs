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

using System.Security.Claims;
using Carcass.Core;

namespace Carcass.Http.Extensions;

/// <summary>
///     Provides extension methods for working with claims in the <see cref="System.Security.Claims.Claim" /> class.
/// </summary>
public static class ClaimExtensions
{
    /// <summary>
    ///     Retrieves the first claim value with the specified claim type from the provided claims.
    /// </summary>
    /// <param name="source">The claims to search within. Can be null.</param>
    /// <param name="claimType">The type of claim to search for. Cannot be null or empty.</param>
    /// <returns>
    ///     The first matching claim value if found and non-whitespace; otherwise, null.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown if <paramref name="claimType" /> is null or whitespace.
    /// </exception>
    public static string? TryGetClaim(this IEnumerable<Claim>? source, string claimType)
    {
        ArgumentVerifier.NotNull(claimType, nameof(claimType));

        if (source is null)
            return null;

        string? claim = source.FirstOrDefault(c =>
            c.Type.Equals(claimType, StringComparison.OrdinalIgnoreCase)
        )?.Value;

        return !string.IsNullOrWhiteSpace(claim) ? claim : null;
    }

    /// <summary>
    ///     Retrieves all non-empty claim values with the specified claim type.
    /// </summary>
    /// <param name="source">The claims to search within. Can be null.</param>
    /// <param name="claimType">The type of claim to search for.</param>
    /// <returns>All matching claim values.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="claimType" /> is null or whitespace.</exception>
    public static IReadOnlyCollection<string> TryGetClaims(this IEnumerable<Claim>? source, string claimType)
    {
        ArgumentVerifier.NotNull(claimType, nameof(claimType));

        if (source is null)
            return [];

        return source
            .Where(claim => claim.Type.Equals(claimType, StringComparison.OrdinalIgnoreCase))
            .Select(claim => claim.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();
    }
}