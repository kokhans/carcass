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

public sealed class TypeAndNumericExtensionsTests
{
    [Fact]
    public void GivenTypes_WhenInspectingNullable_ThenShouldDetectNullableValueTypes()
    {
        // When & Then
        typeof(int?).IsNullable().ShouldBeTrue();
        typeof(int).IsNullable().ShouldBeFalse();
        typeof(string).IsNullable().ShouldBeFalse();
    }

    [Fact]
    public void GivenTypes_WhenGettingDefaultValue_ThenShouldReturnTypeDefault()
    {
        // When & Then
        typeof(int).GetDefaultValue().ShouldBe(0);
        typeof(decimal).GetDefaultValue().ShouldBe(0m);
        typeof(int?).GetDefaultValue().ShouldBeNull();
        typeof(string).GetDefaultValue().ShouldBeNull();
    }

    [Fact]
    public void GivenTypes_WhenInspectingNumeric_ThenShouldDetectNumericTypes()
    {
        // When & Then
        typeof(int).IsNumeric().ShouldBeTrue();
        typeof(decimal).IsNumeric().ShouldBeTrue();
        typeof(int?).IsNumeric().ShouldBeTrue();
        typeof(string).IsNumeric().ShouldBeFalse();
        typeof(DateTime).IsNumeric().ShouldBeFalse();
        typeof(bool).IsNumeric().ShouldBeFalse();
    }

    [Fact]
    public void GivenTypes_WhenInspectingAssignability_ThenShouldCheckTargetType()
    {
        // When & Then
        typeof(List<int>).Implements<IEnumerable<int>>().ShouldBeTrue();
        typeof(int).Implements<IDisposable>().ShouldBeFalse();
    }

    [Fact]
    public void GivenTypes_WhenFormattingFriendlyName_ThenShouldRenderGenericArgumentsAndSuffixes()
    {
        // When & Then
        typeof(int).GetFriendlyName().ShouldBe("Int32");
        typeof(int?).GetFriendlyName().ShouldBe("Int32?");
        typeof(int[]).GetFriendlyName().ShouldBe("Int32[]");
        typeof(Dictionary<string, List<int>>).GetFriendlyName().ShouldBe("Dictionary<String, List<Int32>>");
    }

    [Fact]
    public void GivenNullType_WhenInspecting_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => ((Type) null!).IsNullable());
        Should.Throw<ArgumentNullException>(() => ((Type) null!).GetFriendlyName());
    }

    [Fact]
    public void GivenNumbers_WhenInspectingSigns_ThenShouldReturnExpectedState()
    {
        // When & Then
        1.IsPositive().ShouldBeTrue();
        (-1).IsNegative().ShouldBeTrue();
        0.IsZero().ShouldBeTrue();
        decimal.Zero.IsZero().ShouldBeTrue();
        1.5m.IsPositive().ShouldBeTrue();
        (-2.5).IsNegative().ShouldBeTrue();
    }

    [Fact]
    public void GivenNumbers_WhenCalculatingAbsoluteDifference_ThenShouldReturnDistance()
    {
        // When & Then
        10.AbsoluteDifference(4).ShouldBe(6);
        4.AbsoluteDifference(10).ShouldBe(6);
        (-5).AbsoluteDifference(5).ShouldBe(10);
        1.5m.AbsoluteDifference(4.5m).ShouldBe(3.0m);
    }
}