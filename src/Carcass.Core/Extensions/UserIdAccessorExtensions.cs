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

using Carcass.Core.Accessors.UserId.Abstracts;

namespace Carcass.Core.Extensions;

/// <summary>
///     Provides extension methods for the <see cref="IUserIdAccessor" /> interface to simplify user ID retrieval
///     operations.
/// </summary>
public static class UserIdAccessorExtensions
{
    /// <summary>
    ///     Retrieves the user ID from the provided <see cref="IUserIdAccessor" /> instance.
    /// </summary>
    /// <param name="userIdAccessor">The instance of <see cref="IUserIdAccessor" /> used to retrieve the user ID.</param>
    /// <returns>The user ID as a non-null, non-whitespace string.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the <paramref name="userIdAccessor" /> is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown if the user ID is null, empty, or consists only of whitespace.</exception>
    public static string GetUserId(this IUserIdAccessor userIdAccessor)
    {
        ArgumentVerifier.NotNull(userIdAccessor, nameof(userIdAccessor));

        string? userId = userIdAccessor.TryGetUserId();

        if (string.IsNullOrWhiteSpace(userId))
            throw new InvalidOperationException("UserId is null.");

        return userId;
    }
}