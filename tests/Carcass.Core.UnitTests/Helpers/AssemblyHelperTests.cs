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

using System.Collections.ObjectModel;
using System.Reflection;
using Carcass.Core.Helpers;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Helpers;

public sealed class AssemblyHelperTests
{
    [Fact]
    public void GivenLoadedAssembly_WhenGetTypeInfoFromLoadedAssemblies_ThenShouldFindType()
    {
        // Arrange
        Assembly assembly = typeof(AssemblyHelperTests).Assembly;

        // Act
        TypeInfo? typeInfo = AssemblyHelper.GetTypeInfoFromLoadedAssemblies(
            [assembly],
            typeof(AssemblyHelperTests).FullName
        );

        // Assert
        typeInfo.ShouldNotBeNull();
        typeInfo.AsType().ShouldBe(typeof(AssemblyHelperTests));
    }

    [Fact]
    public void GivenNullOrEmptySource_WhenGetTypeInfoFromLoadedAssemblies_ThenShouldReturnNull()
    {
        // Act & Assert
        AssemblyHelper.GetTypeInfoFromLoadedAssemblies(null, "Any.Type").ShouldBeNull();
        AssemblyHelper.GetTypeInfoFromLoadedAssemblies([], "Any.Type").ShouldBeNull();
        AssemblyHelper.GetTypeInfoFromLoadedAssemblies(
            [typeof(AssemblyHelperTests).Assembly],
            " "
        ).ShouldBeNull();
    }

    [Fact]
    public void GivenLoadedAssembliesSearch_WhenGetLoadedAssemblies_ThenShouldReturnAssembliesWithoutThrowing()
    {
        // Act
        ReadOnlyCollection<Assembly> assemblies = AssemblyHelper.GetLoadedAssemblies();

        // Assert
        assemblies.ShouldNotBeEmpty();
        assemblies.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void GivenCallingTestMethod_WhenGetCallingClassNamespace_ThenShouldReturnTestNamespace()
    {
        // Act
        string? actual = AssemblyHelper.GetCallingClassNamespace();

        // Assert
        actual.ShouldBe(typeof(AssemblyHelperTests).Namespace);
    }
}