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

using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using Swashbuckle.AspNetCore.SwaggerGen;
using Xunit;

namespace Carcass.Modules.UnitTests.Http;

public sealed class HttpModuleRegistrationTests
{
    [Fact]
    public async Task GivenCorsOptions_WhenAddCarcassCorsWithOrigins_ThenShouldRegisterPolicy()
    {
        // Arrange
        ServiceCollection services = new();
        Carcass.Http.Options.CorsOptions options = new()
        {
            AllowedOrigins = ["https://example.com"]
        };

        // Act
        services.AddCarcassCors(options);
        using ServiceProvider provider = services.BuildServiceProvider();
        ICorsPolicyProvider policyProvider = provider.GetRequiredService<ICorsPolicyProvider>();

        // Assert
        CorsPolicy? policy = await policyProvider.GetPolicyAsync(new DefaultHttpContext(), "Carcass");
        policy.ShouldNotBeNull();
        policy.Origins.ShouldContain("https://example.com");
    }

    [Fact]
    public void GivenEmptyAllowedOrigins_WhenAddCarcassCors_ThenShouldThrowArgumentException()
    {
        // Arrange
        ServiceCollection services = new();
        Carcass.Http.Options.CorsOptions options = new();

        // Act & Assert
        Should.Throw<ArgumentException>(() => services.AddCarcassCors(options));
    }

    [Fact]
    public void GivenMissingSwashbuckleConfiguration_WhenAddCarcassSwashbuckle_ThenRegistrationShouldNotBuildProvider()
    {
        // Arrange
        ServiceCollection services = new();
        IConfiguration configuration = new ConfigurationBuilder().Build();

        // Act
        Should.NotThrow(() => services.AddCarcassSwashbuckle(configuration));
        using ServiceProvider provider = services.BuildServiceProvider();

        // Assert
        Should.Throw<InvalidOperationException>(() =>
            provider.GetRequiredService<IOptions<SwaggerGenOptions>>().Value
        );
    }

    [Fact]
    public void GivenSwashbuckleConfiguration_WhenResolveSwaggerGenOptions_ThenShouldConfigureDocument()
    {
        // Arrange
        ServiceCollection services = new();
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Carcass:Swashbuckle:Name"] = "Carcass API",
                    ["Carcass:Swashbuckle:Version"] = "v1"
                }
            )
            .Build();

        // Act
        services.AddCarcassSwashbuckle(configuration);
        using ServiceProvider provider = services.BuildServiceProvider();
        SwaggerGenOptions options = provider.GetRequiredService<IOptions<SwaggerGenOptions>>().Value;

        // Assert
        options.SwaggerGeneratorOptions.SwaggerDocs.ShouldContainKey("v1");
    }
}
