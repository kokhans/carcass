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

using Carcass.Core.Locators;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Locators;

public sealed class ServiceProviderLocatorTests : IDisposable
{
    public ServiceProviderLocatorTests() => ServiceProviderLocator.Reset();

    public void Dispose() => ServiceProviderLocator.Reset();

    [Fact]
    public void GivenUnsetLocator_WhenCurrentAccessed_ThenShouldThrowInvalidOperationException()
    {
        // Act & Assert
        Should.Throw<InvalidOperationException>(() => _ = ServiceProviderLocator.Current);
        ServiceProviderLocator.CurrentOrNull.ShouldBeNull();
    }

    [Fact]
    public void GivenNullServiceProvider_WhenSet_ThenShouldThrowArgumentNullException()
    {
        // Act & Assert
        ArgumentNullException actual = Should.Throw<ArgumentNullException>(() =>
            ServiceProviderLocator.Set(null!)
        );

        actual.ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void GivenServiceProvider_WhenSet_ThenShouldResolveOptionalAndRequiredServices()
    {
        // Arrange
        ServiceProvider provider = new ServiceCollection()
            .AddSingleton("value")
            .BuildServiceProvider();
        using (provider)
        {
            // Act
            ServiceProviderLocator.Set(provider);

            // Assert
            ServiceProviderLocator.Current.GetOptionalService<string>().ShouldBe("value");
            ServiceProviderLocator.Current.GetRequiredService<string>().ShouldBe("value");
            ServiceProviderLocator.Current.GetRequiredService(typeof(string)).ShouldBe("value");
            ServiceProviderLocator.Current.GetOptionalServices<string>().ShouldBe(["value"]);
            ServiceProviderLocator.Current.GetRequiredServices<string>().ShouldBe(["value"]);
        }
    }

    [Fact]
    public void GivenMissingService_WhenGetRequiredService_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();
        ServiceProviderLocator.Set(provider);

        // Act & Assert
        Should.Throw<InvalidOperationException>(() =>
            ServiceProviderLocator.Current.GetRequiredService<Guid>()
        );
        Should.Throw<InvalidOperationException>(() =>
            ServiceProviderLocator.Current.GetRequiredServices<Guid>()
        );
        ServiceProviderLocator.Current.GetOptionalServices<Guid>().ShouldBeNull();
        ServiceProviderLocator.Current.GetOptionalService<Guid>().ShouldBe(default(Guid));
    }

    [Fact]
    public void GivenBuiltProvider_WhenAddCarcassServiceProviderLocator_ThenShouldUseProvidedInstance()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddSingleton(new Marker());
        using ServiceProvider provider = services.BuildServiceProvider();

        // Act
        services.AddCarcassServiceProviderLocator(provider);

        // Assert
        ServiceProviderLocator.CurrentOrNull.ShouldNotBeNull();
        ServiceProviderLocator.Current.GetRequiredService<Marker>()
            .ShouldBeSameAs(provider.GetRequiredService<Marker>());
    }

    [Fact]
    public void GivenNullServices_WhenAddCarcassServiceProviderLocator_ThenShouldThrowArgumentNullException()
    {
        // Arrange
        IServiceCollection? services = null;
        using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();

        // Act & Assert
        ArgumentNullException actual = Should.Throw<ArgumentNullException>(() =>
            services!.AddCarcassServiceProviderLocator(provider)
        );

        actual.ParamName.ShouldBe("services");
    }

    private sealed class Marker;
}
