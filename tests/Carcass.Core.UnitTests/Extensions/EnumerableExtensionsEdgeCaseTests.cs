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

using Carcass.Core.Extensions;
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests.Extensions;

public sealed class EnumerableExtensionsEdgeCaseTests
{
    [Fact]
    public void GivenNullOrEmptyList_WhenRandom_ThenShouldValidateAndReturnDefault()
    {
        // Arrange
        IList<int>? source = null;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => source.Random());
        ((IList<int>) []).Random().ShouldBe(default(int));
    }

    [Fact]
    public void GivenEmptyOrNullList_WhenMultiply_ThenShouldReturnNull()
    {
        // Act & Assert
        ((IList<int>?) null).Multiply().ShouldBeNull();
        ((IList<int>) []).Multiply().ShouldBeNull();
    }

    [Fact]
    public void GivenIntegers_WhenMultiply_ThenShouldReturnProduct()
    {
        // Act
        int? actual = ((IList<int>) [2, 3, 4]).Multiply();

        // Assert
        actual.ShouldBe(24);
    }

    [Fact]
    public void GivenLists_WhenIsSequential_ThenShouldReturnExpectedResult()
    {
        // Act & Assert
        ((IList<int>?) null).IsSequential().ShouldBeNull();
        ((IList<int>) []).IsSequential().ShouldBeNull();
        ((IList<int>) [1, 2, 3]).IsSequential().ShouldBe(true);
        ((IList<int>) [1, 3]).IsSequential().ShouldBe(false);
    }
}