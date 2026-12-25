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

using System.Globalization;
using System.Text.Json;
using Carcass.Core.Json.Converters;
using Shouldly;
using Xunit;

namespace Carcass.Modules.UnitTests.Json;

public sealed class DateOnlyTimeOnlyConverterTests
{
    [Fact]
    public void GivenCustomDateOnlyFormat_WhenRoundTrippingUnderDifferentCulture_ThenShouldUseConfiguredFormat()
    {
        // Arrange
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        JsonSerializerOptions options = new();
        options.Converters.Add(new DateOnlyJsonConverter("dd/MM/yyyy"));
        DateOnly expected = new(2026, 12, 31);

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            // Act
            string json = JsonSerializer.Serialize(expected, options);
            DateOnly actual = JsonSerializer.Deserialize<DateOnly>(json, options);

            // Assert
            json.ShouldBe("\"31/12/2026\"");
            actual.ShouldBe(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void GivenInvalidDateOnlyJson_WhenDeserialize_ThenShouldThrowJsonException()
    {
        // Arrange
        JsonSerializerOptions options = new();
        options.Converters.Add(new DateOnlyJsonConverter("yyyy-MM-dd"));

        // Act & Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<DateOnly>("\"not-a-date\"", options));
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<DateOnly>("123", options));
    }

    [Fact]
    public void GivenCustomTimeOnlyFormat_WhenRoundTrippingUnderDifferentCulture_ThenShouldUseConfiguredFormat()
    {
        // Arrange
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        JsonSerializerOptions options = new();
        options.Converters.Add(new TimeOnlyJsonConverter("HH:mm"));
        TimeOnly expected = new(13, 45);

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");

            // Act
            string json = JsonSerializer.Serialize(expected, options);
            TimeOnly actual = JsonSerializer.Deserialize<TimeOnly>(json, options);

            // Assert
            json.ShouldBe("\"13:45\"");
            actual.ShouldBe(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void GivenInvalidTimeOnlyJson_WhenDeserialize_ThenShouldThrowJsonException()
    {
        // Arrange
        JsonSerializerOptions options = new();
        options.Converters.Add(new TimeOnlyJsonConverter("HH:mm:ss.fff"));

        // Act & Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<TimeOnly>("\"not-a-time\"", options));
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<TimeOnly>("null", options));
    }
}