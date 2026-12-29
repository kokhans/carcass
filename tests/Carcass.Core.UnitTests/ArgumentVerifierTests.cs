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
using Shouldly;
using Xunit;

namespace Carcass.Core.UnitTests;

public sealed class ArgumentVerifierTests
{
    [Fact]
    public void GivenNullCollection_WhenNotReadOnly_ThenShouldThrowArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() => ArgumentVerifier.NotReadOnly<string>(null!));
    }

    [Fact]
    public void GivenReadOnlyCollection_WhenNotReadOnly_ThenShouldThrowArgumentException()
    {
        // Arrange
        ReadOnlyCollection<string> collection = new List<string>().AsReadOnly();

        // Act & Assert
        Should.Throw<ArgumentException>(() => ArgumentVerifier.NotReadOnly(collection));
    }

    [Fact]
    public void GivenDefaultStruct_WhenNotDefault_ThenShouldThrowArgumentException()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(() => ArgumentVerifier.NotDefault(Guid.Empty));
    }

    [Fact]
    public void GivenFalseCondition_WhenRequires_ThenShouldThrowArgumentExceptionWithMessage()
    {
        // Act & Assert
        ArgumentException exception = Should.Throw<ArgumentException>(() =>
            ArgumentVerifier.Requires(false, "Condition failed.")
        );
        exception.Message.ShouldContain("Condition failed.");
    }

    [Fact]
    public void GivenTrueCondition_WhenRequires_ThenShouldNotThrow()
    {
        // Act & Assert
        Should.NotThrow(() => ArgumentVerifier.Requires(true, "Condition passed."));
    }
}