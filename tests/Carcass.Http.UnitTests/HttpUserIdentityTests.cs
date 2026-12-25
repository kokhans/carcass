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
using Carcass.Core.Accessors.UserId.Abstracts;
using Carcass.Http.Accessors.UserId;
using Carcass.Http.Accessors.UserId.Abstracts;
using Carcass.Http.Providers.UserId;
using Carcass.Http.Settings;
using Carcass.Logging.Adapters;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xunit;

namespace Carcass.Http.UnitTests;

public sealed class HttpUserIdentityTests
{
    [Fact]
    public void GivenHttpContext_WhenAccessorUsesProvider_ThenShouldReturnCurrentUserId()
    {
        // Arrange
        DefaultHttpContext httpContext = new();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "user-1")]));
        HttpContextAccessor accessor = new() { HttpContext = httpContext };
        HttpUserIdentityProvider provider = new(
            new LoggerAdapterFactory(NullLoggerFactory.Instance),
            accessor,
            new HttpUserIdentityProviderSettings("sub")
        );

        // Act
        HttpUserIdAccessor userIdAccessor = new(provider);
        string? actual = userIdAccessor.TryGetUserId();

        // Assert
        actual.ShouldBe("user-1");
    }

    [Fact]
    public void GivenDuplicateUserIdClaims_WhenTryGetUserId_ThenShouldReturnFirstValue()
    {
        // Arrange
        DefaultHttpContext httpContext = new();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("sub", "first"),
                    new Claim("sub", "second")
                ]
            )
        );
        HttpContextAccessor accessor = new() { HttpContext = httpContext };
        HttpUserIdentityProvider provider = new(
            new LoggerAdapterFactory(NullLoggerFactory.Instance),
            accessor,
            new HttpUserIdentityProviderSettings("sub")
        );

        // Act & Assert
        provider.TryGetUserId().ShouldBe("first");
    }

    [Fact]
    public void GivenNoRegisteredProvider_WhenHttpUserIdAccessorCreated_ThenShouldReturnNull()
    {
        // Arrange
        HttpUserIdAccessor accessor = new(null);

        // Act & Assert
        accessor.TryGetUserId().ShouldBeNull();
    }

    [Fact]
    public void GivenRegisteredHttpIdentityServices_WhenResolved_ThenShouldShareSingleAccessorInstance()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddLogging();
        services.AddCarcassLoggerAdapterFactory();
        services.AddHttpContextAccessor();
        services.AddCarcassHttpUserIdentityProvider(new HttpUserIdentityProviderSettings("sub"));
        services.AddCarcassHttpUserIdAccessor();
        using ServiceProvider provider = services.BuildServiceProvider();

        // Act
        IUserIdAccessor userIdAccessor = provider.GetRequiredService<IUserIdAccessor>();
        IHttpUserIdAccessor httpUserIdAccessor = provider.GetRequiredService<IHttpUserIdAccessor>();

        // Assert
        userIdAccessor.ShouldBeAssignableTo<HttpUserIdAccessor>();
        httpUserIdAccessor.ShouldBeSameAs(userIdAccessor);
    }
}