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
///     Provides claim and permission helpers for <see cref="ClaimsPrincipal" />.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    ///     Determines whether the principal has a claim with the specified type and optional value.
    /// </summary>
    /// <param name="principal">The claims principal.</param>
    /// <param name="claimType">The claim type.</param>
    /// <param name="value">The optional expected claim value.</param>
    /// <returns><c>true</c> when a matching claim exists.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="claimType" /> is null or empty.</exception>
    public static bool HasClaim(this ClaimsPrincipal? principal, string claimType, string? value = null)
    {
        ArgumentVerifier.NotNull(claimType, nameof(claimType));

        if (principal is null)
            return false;

        IEnumerable<Claim> claims = principal.Claims.Where(claim =>
            claim.Type.Equals(claimType, StringComparison.OrdinalIgnoreCase)
        );
        return value is null
            ? claims.Any()
            : claims.Any(claim => string.Equals(claim.Value, value, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Determines whether the principal has the specified permission claim.
    /// </summary>
    /// <param name="principal">The claims principal.</param>
    /// <param name="permission">The required permission.</param>
    /// <param name="permissionClaimType">The permission claim type.</param>
    /// <returns><c>true</c> when the permission is present.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a required string argument is empty.</exception>
    public static bool HasPermission(
        this ClaimsPrincipal? principal,
        string permission,
        string permissionClaimType = "permission"
    )
    {
        ArgumentVerifier.NotNull(permission, nameof(permission));
        ArgumentVerifier.NotNull(permissionClaimType, nameof(permissionClaimType));

        if (principal is null)
            return false;

        foreach (string claimValue in GetPermissions(principal, permissionClaimType))
        {
            if (claimValue == "*" || string.Equals(claimValue, permission, StringComparison.OrdinalIgnoreCase))
                return true;
            if (claimValue.EndsWith(".*", StringComparison.Ordinal) &&
                permission.StartsWith(claimValue[..^1], StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Gets all permissions from the principal.
    /// </summary>
    /// <param name="principal">The claims principal.</param>
    /// <param name="permissionClaimType">The permission claim type.</param>
    /// <returns>The distinct permission values.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="permissionClaimType" /> is empty.</exception>
    public static IReadOnlyCollection<string> GetPermissions(
        this ClaimsPrincipal? principal,
        string permissionClaimType = "permission"
    )
    {
        ArgumentVerifier.NotNull(permissionClaimType, nameof(permissionClaimType));

        if (principal is null)
            return [];

        IEnumerable<string> values = principal.Claims
            .Where(claim => claim.Type.Equals(permissionClaimType, StringComparison.OrdinalIgnoreCase))
            .SelectMany(claim => claim.Value.Split((char[]) [' ', ','], StringSplitOptions.RemoveEmptyEntries));
        if (permissionClaimType.Equals("permission", StringComparison.OrdinalIgnoreCase))
        {
            values = values.Concat(
                principal.Claims
                    .Where(claim => claim.Type.Equals("scope", StringComparison.OrdinalIgnoreCase) ||
                                    claim.Type.Equals("scp", StringComparison.OrdinalIgnoreCase))
                    .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            );
        }

        return values.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }
}