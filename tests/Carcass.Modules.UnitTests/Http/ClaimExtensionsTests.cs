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
using Carcass.Http.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Http;

public sealed class ClaimExtensionsTests
{
    [Fact]
    public void GivenDuplicateClaims_WhenTryGetClaim_ThenShouldReturnFirstWithoutThrowing()
    {
        // Arrange
        Claim[] claims =
        [
            new("sub", "first"),
            new("sub", "second")
        ];

        // Act
        string? actual = claims.TryGetClaim("sub");

        // Assert
        actual.ShouldBe("first");
    }

    [Fact]
    public void GivenCaseInsensitiveClaimType_WhenTryGetClaim_ThenShouldMatch()
    {
        // Arrange
        Claim[] claims = [new("Sub", "value")];

        // Act
        string? actual = claims.TryGetClaim("sub");

        // Assert
        actual.ShouldBe("value");
    }

    [Fact]
    public void GivenNullOrBlankSource_WhenTryGetClaim_ThenShouldReturnNull()
    {
        // Arrange
        IEnumerable<Claim>? source = null;
        Claim[] blankClaims = [new("sub", "  ")];

        // Act & Assert
        source.TryGetClaim("sub").ShouldBeNull();
        blankClaims.TryGetClaim("sub").ShouldBeNull();
    }

    [Fact]
    public void GivenBlankClaimType_WhenTryGetClaim_ThenShouldThrowArgumentNullException()
    {
        // Arrange
        Claim[] claims = [new("sub", "value")];

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => claims.TryGetClaim(" "));
    }
}